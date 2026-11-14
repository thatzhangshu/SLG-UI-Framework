using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    public sealed class UIBindingWindow : EditorWindow
    {
        [SerializeField] private UIBindingManifest manifest;
        private Vector2 scroll;
        private string message;

        [MenuItem("Tools/SLG/UI Binding")]
        public static void Open() => GetWindow<UIBindingWindow>("UI 组件绑定");

        private void OnEnable()
        {
            if (Selection.activeObject is UIBindingManifest selected) manifest = selected;
            minSize = new Vector2(540, 360);
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("选择 Prefab / Variant 和 partial 业务脚本。绑定写入当前资产，同脚本的配置共用一套字段。自动同步只处理已确认的绑定。", MessageType.Info);
            bool enabled = EditorGUILayout.Toggle("保存后自动同步（项目）", UIBindingAutoSync.Enabled);
            if (enabled != UIBindingAutoSync.Enabled) UIBindingAutoSync.SetEnabled(enabled);
            EditorGUILayout.LabelField(UIBindingAutoSync.Status);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("重新检查自动同步")) Run(UIBindingAutoSync.EnqueueAll);
            if (GUILayout.Button("检查全部绑定")) Run(() => { UIBindingProject.ValidateAll(); message = "项目绑定检查通过。"; });
            EditorGUILayout.EndHorizontal();
            foreach (string error in UIBindingAutoSync.Errors) EditorGUILayout.HelpBox(error, MessageType.Warning);
            using (new EditorGUI.DisabledScope(UIBindingPipeline.IsPending || EditorApplication.isCompiling))
            {
                manifest = (UIBindingManifest)EditorGUILayout.ObjectField("绑定配置", manifest, typeof(UIBindingManifest), false);
                if (GUILayout.Button("新建绑定配置")) CreateManifest();
                if (manifest) DrawManifest();
            }
            EditorGUILayout.HelpBox(UIBindingPipeline.Status, MessageType.Info);
            if (UIBindingPipeline.HasFailedJob)
            {
                using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || EditorApplication.isUpdating))
                {
                    if (GUILayout.Button("重试失败任务")) Run(UIBindingPipeline.Retry);
                    if (GUILayout.Button("清除失败任务（保留代码和 Prefab）")) Run(UIBindingPipeline.DiscardFailedJob);
                }
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
        }

        private void CreateManifest()
        {
            string path = EditorUtility.SaveFilePanelInProject("保存绑定配置", "UIBindingManifest", "asset",
                "请选择 Editor 文件夹内的位置。", "Assets/_Project/Scripts/Editor/UI/Binding");
            if (string.IsNullOrEmpty(path)) return;
            if (!path.Contains("/Editor/")) { message = "配置应放在 Editor 文件夹中。"; return; }
            if (System.IO.File.Exists(path)) { message = "该路径已有资产，请选择新的文件名。"; return; }
            manifest = CreateInstance<UIBindingManifest>();
            AssetDatabase.CreateAsset(manifest, path);
            Selection.activeObject = manifest;
        }

        private void DrawManifest()
        {
            UIBindingChanges.EnsureIds(manifest);
            using var serialized = new SerializedObject(manifest);
            serialized.Update();
            EditorGUILayout.PropertyField(serialized.FindProperty("prefab"), new GUIContent("目标 Prefab"));
            EditorGUILayout.PropertyField(serialized.FindProperty("script"), new GUIContent("业务脚本"));
            EditorGUILayout.PropertyField(serialized.FindProperty("autoSync"), new GUIContent("此配置触发自动同步", "同脚本的配置会作为一组处理；关闭此项不改变共享字段约束。"));
            var entries = serialized.FindProperty("entries");
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("fieldName"), new GUIContent("字段名称"));
                bool remove = GUILayout.Button("移除", GUILayout.Width(48));
                EditorGUILayout.EndHorizontal();
                var target = entry.FindPropertyRelative("target");
                var typeName = entry.FindPropertyRelative("typeName");
                Object previous = target.objectReferenceValue;
                EditorGUILayout.PropertyField(target, new GUIContent("目标组件 / 节点"));
                if (previous != target.objectReferenceValue) SetDefaultType(target, typeName);
                if (manifest.prefab && GUILayout.Button("从 Prefab 选择对象"))
                    ShowTargets(i);
                DrawType(target.objectReferenceValue, typeName);
                EditorGUILayout.EndVertical();
                if (remove) { entries.DeleteArrayElementAtIndex(i); break; }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("添加绑定"))
            {
                int index = entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("fieldName").stringValue = "";
                entry.FindPropertyRelative("id").stringValue = Guid.NewGuid().ToString("N");
                entry.FindPropertyRelative("target").objectReferenceValue = null;
                entry.FindPropertyRelative("typeName").stringValue = "";
            }
            if (serialized.ApplyModifiedProperties()) message = "配置已修改。保存配置或点击生成后生效。";
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("扫描未绑定组件")) Run(() => UIBindingCandidateWindow.Open(manifest));
            if (GUILayout.Button("导入已有生成字段")) Run(() => UIBindingCandidates.ImportExisting(manifest));
            if (GUILayout.Button("保存配置")) Run(() => {
                AssetDatabase.SaveAssetIfDirty(manifest);
                UIBindingAutoSync.NotifyAssets(new[] { AssetDatabase.GetAssetPath(manifest) });
                message = "配置已保存。";
            });
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("预览变更 / 检查配置")) Run(() =>
            {
                var report = UIBindingChanges.Analyze(manifest);
                message = report.ToString();
                UIBindingGenerator.CheckChanges(manifest);
                var group = UIBindingProject.GroupFor(manifest);
                UIBindingProject.ValidateGroup(group);
                message = "配置有效。共用此脚本的配置：\n" + string.Join("\n", group.Select(AssetDatabase.GetAssetPath)) + "\n" + report;
            });
            if (GUILayout.Button("生成并绑定")) Run(() =>
            {
                UIBindingPipeline.GenerateAndBind(manifest);
                message = null;
            });
            EditorGUILayout.EndHorizontal();
        }

        private static void SetDefaultType(SerializedProperty target, SerializedProperty typeName)
        {
            typeName.stringValue = UIBindingChanges.TypeAfterSelection(typeName.stringValue, target.objectReferenceValue);
        }

        private static void DrawType(Object target, SerializedProperty property)
        {
            if (!target) return;
            var types = new List<Type>();
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                if (type == typeof(GameObject) || typeof(Component).IsAssignableFrom(type))
                    types.Add(type);
            }
            if (types.Count == 0) { EditorGUILayout.LabelField("请选择 GameObject 或组件。"); return; }
            int index = types.FindIndex(t => UIBindingGenerator.TypeName(t) == property.stringValue);
            var labels = new[] { "请选择兼容类型（当前：" + property.stringValue + "）" }.Concat(types.Select(t => t.FullName)).ToArray();
            int next = EditorGUILayout.Popup("字段类型", index + 1, labels);
            if (next > 0) property.stringValue = UIBindingGenerator.TypeName(types[next - 1]);
            if (index < 0) EditorGUILayout.HelpBox("目标与原声明类型不兼容，请选择正确组件。改变已有字段类型会被迁移检查阻止。", MessageType.Warning);
        }

        private void ShowTargets(int entryIndex)
        {
            var menu = new GenericMenu();
            foreach (var node in manifest.prefab.GetComponentsInChildren<Transform>(true))
            {
                string path = UIBindingChanges.TargetPath(node.gameObject);
                AddTarget(menu, path + "/GameObject", entryIndex, node.gameObject);
                var components = node.GetComponents<Component>();
                for (int i = 0; i < components.Length; i++)
                    if (components[i]) AddTarget(menu, path + "/" + components[i].GetType().Name + " [" + i + "]", entryIndex, components[i]);
            }
            menu.ShowAsContext();
        }

        private void AddTarget(GenericMenu menu, string label, int index, Object target)
        {
            var selectedManifest = manifest;
            string entryId = selectedManifest.entries[index].id;
            menu.AddItem(new GUIContent(label), false, () =>
            {
                if (!selectedManifest) return;
                var entry = selectedManifest.entries.Find(e => e.id == entryId);
                if (entry == null) return;
                Undo.RecordObject(selectedManifest, "选择 UI 绑定对象");
                entry.target = target;
                entry.typeName = UIBindingChanges.TypeAfterSelection(entry.typeName, target);
                EditorUtility.SetDirty(selectedManifest);
                Repaint();
            });
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception error) { message = error.Message; }
        }
    }
}
