using System;
using SLG.Framework.UI.Configuration;
using UnityEditor;
using UnityEngine;

namespace SLG.Editor.UI
{
    [CustomEditor(typeof(UICatalog))]
    public sealed class UICatalogEditor : UnityEditor.Editor
    {
        private string result;
        private MessageType messageType;
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("页面行为以此目录为唯一来源。DirectPrefab 与 Resources 二选一；Item 和动画参数仍在 Prefab 上配置。运行中修改目录不会改变已初始化的快照。", MessageType.Info);
            DrawDefaultInspector();
            if (GUILayout.Button("验证 UI Catalog"))
            {
                try { UICatalogValidator.Validate((UICatalog)target); result = "验证通过"; messageType = MessageType.Info; }
                catch (Exception error) { result = error.Message; messageType = MessageType.Error; }
            }
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, messageType);
        }
    }

    [CustomPropertyDrawer(typeof(UICatalogEntry))]
    public sealed class UICatalogEntryDrawer : PropertyDrawer
    {
        private static readonly string[] Fields =
            { "key", "source", "prefab", "resourcePath", "type", "layer", "instancePolicy", "cachePolicy", "closeByMask", "backPolicy" };

        // 两种来源字段都保留可见，以便发现并清除无效的残留引用；不在绘制 Inspector 时悄悄改资产。
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            (property.isExpanded ? Fields.Length + 1 : 1) * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            string key = property.FindPropertyRelative("key").stringValue;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded,
                string.IsNullOrEmpty(key) ? label.text : key, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                foreach (string field in Fields)
                {
                    position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                    EditorGUI.PropertyField(position, property.FindPropertyRelative(field));
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }
    }
}
