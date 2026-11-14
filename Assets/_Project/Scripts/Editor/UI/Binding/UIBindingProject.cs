using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SLG.Editor.UI.Binding
{
    /// <summary>One field contract per script; one reference mapping per prefab and script pair.</summary>
    public static class UIBindingProject
    {
        public static List<UIBindingManifest> FindAll() => AssetDatabase.FindAssets("t:UIBindingManifest", new[] { "Assets" })
            .Select(g => AssetDatabase.LoadAssetAtPath<UIBindingManifest>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(m => m).OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal).ToList();

        public static List<UIBindingManifest> GroupFor(UIBindingManifest manifest)
        {
            var group = FindAll().Where(m => m.script == manifest.script && m != manifest).ToList();
            // Transient drafts used for preview replace their own asset mapping, not a second owner.
            if (!EditorUtility.IsPersistent(manifest)) group.RemoveAll(m => m.prefab == manifest.prefab);
            group.Add(manifest);
            return group.OrderBy(m => m.prefab ? AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(m.prefab)).Length : 0)
                .ThenBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal).ToList();
        }

        public static void ValidateGroup(IReadOnlyList<UIBindingManifest> group)
        {
            var owners = new HashSet<GameObject>();
            string contract = null;
            string firstPath = null;
            foreach (var manifest in group)
            {
                string path = AssetDatabase.GetAssetPath(manifest);
                try
                {
                    UIBindingGenerator.Validate(manifest);
                    if (!owners.Add(manifest.prefab)) throw new ArgumentException("同一 Prefab 和脚本有多份配置，无法确定引用归属。");
                    string current = string.Join("\n", manifest.entries.OrderBy(e => e.fieldName, StringComparer.Ordinal)
                        .Select(e => e.fieldName + ":" + UIBindingGenerator.TypeName(UIBindingGenerator.FieldType(e))));
                    if (contract != null && contract != current)
                        throw new ArgumentException("同脚本的字段名/类型必须完全一致；请同步所有配置后再生成。冲突配置：" + firstPath);
                    contract = current;
                    firstPath ??= path;
                }
                catch (Exception error) { throw new ArgumentException(path + ": " + error.Message, error); }
            }
        }

        public static bool IsCurrent(UIBindingManifest manifest)
        {
            UIBindingGenerator.CheckChanges(manifest);
            string path = UIBindingGenerator.OutputPath(manifest);
            if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n", "\n") != UIBindingGenerator.BuildSource(manifest)) return false;
            if (!UIBindingPipeline.FieldsCompiled(manifest)) return false;
            using var owner = new SerializedObject(manifest.prefab.GetComponent(manifest.script.GetClass()));
            foreach (var entry in manifest.entries)
            {
                var property = owner.FindProperty(entry.fieldName);
                if (property == null || property.objectReferenceValue != entry.target) return false;
            }
            return UIBindingChanges.Analyze(manifest).Changes.Count == 0;
        }

        public static List<string> CollectErrors()
        {
            var errors = new List<string>();
            if (UIBindingPipeline.IsPending || UIBindingPipeline.HasFailedJob) errors.Add("绑定任务尚未完成：" + UIBindingPipeline.Status);
            if (UIBindingAutoSync.HasQueuedWork) errors.Add("自动同步队列尚未处理完，请等待或在关闭自动同步后手动完成绑定。");
            var manifests = FindAll();
            foreach (var group in manifests.GroupBy(m => m.script))
            {
                try { ValidateGroup(group.ToList()); }
                catch (Exception error) { errors.Add(error.Message); }
            }
            foreach (var manifest in manifests)
            {
                string path = AssetDatabase.GetAssetPath(manifest);
                try
                {
                    if (!path.Contains("/Editor/")) throw new ArgumentException("绑定配置必须保存到 Editor 目录。");
                    if (EditorUtility.IsDirty(manifest)) throw new ArgumentException("配置存在未保存修改，请先保存。");
                    if (UIBindingPipeline.HasUnsavedStage(manifest)) throw new ArgumentException("目标 Prefab 编辑模式中有未保存修改。");
                    if (!IsCurrent(manifest)) throw new ArgumentException("绑定已过期：请生成并绑定（代码、编译字段、Prefab 引用或成功快照不一致）。");
                }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            // Detect a copied root prefab using a generated view without its own mapping.
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!root) continue;
                foreach (var owner in root.GetComponents<MonoBehaviour>())
                {
                    if (!owner) continue;
                    var script = MonoScript.FromMonoBehaviour(owner);
                    string output = Path.ChangeExtension(AssetDatabase.GetAssetPath(script), null) + ".Bindings.g.cs";
                    if (!File.Exists(output) || !File.ReadAllText(output).StartsWith("// <auto-generated by " + UIBindingGenerator.ToolName + " ")) continue;
                    if (!manifests.Any(m => m.prefab == root && m.script == script)) errors.Add(path + ": 使用生成绑定的根组件缺少 Manifest：" + owner.GetType().Name);
                }
            }
            return errors.Distinct().ToList();
        }

        [MenuItem("Tools/SLG/Validate UI Bindings")]
        public static void ValidateAll()
        {
            var errors = CollectErrors();
            if (errors.Count > 0) throw new InvalidOperationException("[UI Binding]\n" + string.Join("\n", errors));
            Debug.Log("[UI Binding] Project validation passed: " + FindAll().Count + " manifests.");
        }
    }

    public sealed class UIBindingBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;
        public void OnPreprocessBuild(BuildReport report)
        {
            try { UIBindingProject.ValidateAll(); }
            catch (Exception error) { throw new BuildFailedException(error.Message); }
        }
    }
}
