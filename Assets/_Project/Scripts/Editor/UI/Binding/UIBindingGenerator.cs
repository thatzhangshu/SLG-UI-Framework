using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    public static class UIBindingGenerator
    {
        public const string ToolName = "SLG.UIBinding";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly HashSet<string> Keywords = new(
            ("abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while").Split(' '));

        public static string TypeName(Type type) => type.FullName + ", " + type.Assembly.GetName().Name;
        public static string OutputPath(UIBindingManifest manifest) =>
            Path.ChangeExtension(AssetDatabase.GetAssetPath(manifest.script), null) + ".Bindings.g.cs";

        public static GameObject TargetObject(Object target) =>
            !target ? null : target is Component component ? component.gameObject : target as GameObject;

        public static Type FieldType(UIBindingManifest.Entry entry)
        {
            var type = Type.GetType(entry.typeName ?? "");
            if (type == null || type.IsGenericType || type.IsNested || !type.IsVisible ||
                (type != typeof(GameObject) && !typeof(Component).IsAssignableFrom(type)))
                throw new ArgumentException($"字段 {entry.fieldName} 的类型无效，请重新选择类型。");
            return type;
        }

        public static Type Validate(UIBindingManifest manifest)
        {
            if (!manifest || !manifest.prefab || !manifest.script)
                throw new ArgumentException("请选择配置、Prefab 和业务脚本。");
            string prefabPath = AssetDatabase.GetAssetPath(manifest.prefab);
            if (!EditorUtility.IsPersistent(manifest.prefab) ||
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != manifest.prefab ||
                (PrefabUtility.GetPrefabAssetType(manifest.prefab) != PrefabAssetType.Regular &&
                 PrefabUtility.GetPrefabAssetType(manifest.prefab) != PrefabAssetType.Variant))
                throw new ArgumentException("请选择普通 Prefab 或 Variant 资产的根节点。");
            string scriptPath = AssetDatabase.GetAssetPath(manifest.script);
            var ownerType = manifest.script.GetClass();
            if (ownerType == null || !typeof(MonoBehaviour).IsAssignableFrom(ownerType) ||
                ownerType.IsGenericType || ownerType.IsNested || !ownerType.IsPublic)
                throw new ArgumentException("请选择已编译的 public MonoBehaviour 业务类。");
            if (!scriptPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                Path.GetFileNameWithoutExtension(scriptPath) != ownerType.Name)
                throw new ArgumentException("业务脚本应位于 Assets 中，且文件名与类名一致。");
            if (!CompilationPipeline.GetAssemblies(AssembliesType.Player).Any(a => a.name == ownerType.Assembly.GetName().Name))
                throw new ArgumentException("业务类必须属于可用于运行时的程序集。");
            string source = File.ReadAllText(scriptPath);
            source = Regex.Replace(source, @"/\*[\s\S]*?\*/|//[^\r\n]*|@?""(?:""""|\\.|[^""\\])*""", "");
            if (!Regex.IsMatch(source, @"\bpartial\s+class\s+" + Regex.Escape(ownerType.Name) + @"\b"))
                throw new ArgumentException("请先将业务类声明为 public partial class，再生成绑定。");
            if (manifest.prefab.GetComponents(ownerType).Length != 1)
                throw new ArgumentException("Prefab 根节点必须且只能挂载一个目标业务组件。");
            if (manifest.entries == null || manifest.entries.Count == 0)
                throw new ArgumentException("请至少添加一个绑定。");

            var names = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var runtimeAssemblies = new HashSet<string>(CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(a => (a.flags & AssemblyFlags.EditorAssembly) != 0).Select(a => a.name));
            foreach (var entry in manifest.entries)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id) && !ids.Add(entry.id))
                    throw new ArgumentException("绑定 ID 重复，请删除重复条目后通过“添加绑定”重新创建。");
                if (entry == null || string.IsNullOrEmpty(entry.fieldName) ||
                    !Regex.IsMatch(entry.fieldName, @"^[A-Za-z_][A-Za-z0-9_]*$") ||
                    Keywords.Contains(entry.fieldName) || entry.fieldName == ownerType.Name || !names.Add(entry.fieldName))
                    throw new ArgumentException("字段名称必须是唯一的合法 C# 标识符。");
                var type = FieldType(entry);
                if (runtimeAssemblies.Contains(type.Assembly.GetName().Name) || type.Assembly.GetName().Name.StartsWith("UnityEditor"))
                    throw new ArgumentException("不能绑定 Editor 专用组件。");
                var target = TargetObject(entry.target);
                if (!target)
                {
                    var previous = manifest.lastBindings.Find(s => s.id == entry.id);
                    throw new ArgumentException($"组件丢失 {entry.fieldName}，原位置：{previous?.targetPath ?? "未记录"}。请明确选择替代组件。");
                }
                if (!target || !EditorUtility.IsPersistent(entry.target) || !type.IsInstanceOfType(entry.target) ||
                    target.transform.root != manifest.prefab.transform || AssetDatabase.GetAssetPath(entry.target) != prefabPath)
                    throw new ArgumentException($"字段 {entry.fieldName} 必须引用所选 Prefab 内的有效对象，且类型匹配。");
                for (var declaring = ownerType; declaring != null; declaring = declaring.BaseType)
                foreach (var member in declaring.GetMember(entry.fieldName, Members | BindingFlags.DeclaredOnly))
                {
                    if (!(member is FieldInfo field) || field.DeclaringType != ownerType ||
                        field.GetCustomAttribute<GeneratedCodeAttribute>()?.Tool != ToolName)
                        throw new ArgumentException($"字段 {entry.fieldName} 与业务成员冲突。请先将原声明迁移到生成文件。");
                }
            }
            return ownerType;
        }

        public static string BuildSource(UIBindingManifest manifest)
        {
            var owner = Validate(manifest);
            string scriptGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(manifest.script));
            var text = new StringBuilder();
            text.AppendLine("// <auto-generated by " + ToolName + " " + scriptGuid + ">");
            text.AppendLine("// Edit bindings through Tools/SLG/UI Binding. Business code belongs in the main partial file.");
            bool hasNamespace = !string.IsNullOrEmpty(owner.Namespace);
            if (hasNamespace)
            {
                text.AppendLine("namespace " + owner.Namespace);
                text.AppendLine("{");
            }
            string indent = hasNamespace ? "    " : "";
            text.AppendLine(indent + "public partial class " + owner.Name);
            text.AppendLine(indent + "{");
            foreach (var entry in manifest.entries.OrderBy(e => e.fieldName, StringComparer.Ordinal))
            {
                text.AppendLine(indent + "    [global::System.CodeDom.Compiler.GeneratedCode(\"" + ToolName + "\", \"1\")]");
                text.AppendLine(indent + "    [global::UnityEngine.SerializeField]");
                text.AppendLine(indent + "    private global::" + FieldType(entry).FullName + " " + entry.fieldName + ";");
                text.AppendLine();
            }
            text.AppendLine(indent + "}");
            if (hasNamespace) text.AppendLine("}");
            return text.ToString().Replace("\r\n", "\n");
        }

        public static bool WriteSource(UIBindingManifest manifest)
        {
            CheckChanges(manifest);
            UIBindingProject.ValidateGroup(UIBindingProject.GroupFor(manifest));
            string source = BuildSource(manifest);
            string path = OutputPath(manifest);
            if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == source) return false;
            File.WriteAllText(path, source, new UTF8Encoding(false));
            return true;
        }

        public static UIBindingChanges.Report CheckChanges(UIBindingManifest manifest)
        {
            string source = BuildSource(manifest);
            var report = UIBindingChanges.Analyze(manifest);
            if (report.Errors.Count > 0) throw new InvalidOperationException(report.ToString());
            string path = OutputPath(manifest);
            if (File.Exists(path))
            {
                string old = File.ReadAllText(path).Replace("\r\n", "\n");
                if (old.Split('\n')[0] != source.Split('\n')[0])
                    throw new InvalidOperationException("输出文件不属于当前生成器和业务脚本，已停止覆盖。");
                foreach (Match field in Regex.Matches(old, @"private global::([\w.]+) (\w+);"))
                {
                    string name = field.Groups[2].Value;
                    var entry = manifest.entries.Find(e => e.fieldName == name);
                    if (entry == null || FieldType(entry).FullName != field.Groups[1].Value)
                        throw new InvalidOperationException($"已有字段 {name} 被删除、改名或改变类型。需要人工迁移业务引用和序列化数据，已阻止覆盖。");
                }
            }
            return report;
        }
    }
}
