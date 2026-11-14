using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SLG.Editor.UI.Binding
{
    public sealed class UIBindingCandidateWindow : EditorWindow
    {
        private UIBindingManifest manifest;
        private List<UIBindingCandidates.Candidate> candidates;
        private Vector2 scroll;
        private string error;

        public static void Open(UIBindingManifest manifest)
        {
            var window = GetWindow<UIBindingCandidateWindow>("选择新增绑定");
            window.manifest = manifest;
            window.candidates = UIBindingCandidates.Scan(manifest);
            window.minSize = new Vector2(650, 350);
        }

        private void OnGUI()
        {
            if (!manifest || candidates == null) { EditorGUILayout.HelpBox("请从绑定窗口重新扫描候选组件。", MessageType.Info); return; }
            EditorGUILayout.HelpBox("仅勾选业务代码需要访问的组件，确认字段名后添加。扫描不会修改 Prefab 或生成代码；保存配置后，已开启的自动同步会处理它。同脚本的其他配置也需要补齐相同字段。", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var candidate in candidates)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                candidate.selected = EditorGUILayout.ToggleLeft(UIBindingChanges.TargetPath(candidate.target), candidate.selected);
                candidate.fieldName = EditorGUILayout.TextField("字段名称", candidate.fieldName);
                EditorGUILayout.LabelField("声明类型", candidate.typeName);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || UIBindingPipeline.IsPending))
            if (GUILayout.Button("确认添加所选绑定并保存配置"))
            {
                try { UIBindingCandidates.AddSelected(manifest, candidates); candidates = UIBindingCandidates.Scan(manifest); error = null; }
                catch (Exception exception) { error = exception.Message; }
            }
        }
    }
}
