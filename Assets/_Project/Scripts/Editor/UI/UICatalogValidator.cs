using System;
using System.Collections.Generic;
using System.IO;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Configuration;
using UnityEditor;
using UnityEngine;

namespace SLG.Editor.UI
{
    /// <summary>仅检查资产，不注册目录，也不通过 Resources.Load 提前加载运行时页面。</summary>
    public static class UICatalogValidator
    {
        public static void Validate(UICatalog catalog)
        {
            if (!catalog) throw new ArgumentException("UI Catalog asset is missing.");
            var definitions = catalog.CreateDefinitions();
            UIRegistry.Validate(definitions);
            var used = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in definitions)
            {
                string path = definition.Source == UIResourceSource.DirectPrefab
                    ? AssetDatabase.GetAssetPath(definition.Prefab) : ResolveResource(definition);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!root || !PrefabUtility.IsPartOfPrefabAsset(root))
                    throw Error(definition, "必须引用项目中的 Prefab 资产");
                var component = root.GetComponent<UIBase>();
                definition.ValidatePrefab(component);
                if (definition.Source == UIResourceSource.DirectPrefab && component != definition.Prefab)
                    throw Error(definition, "必须引用 Prefab 根节点上的 UIBase");
                if (!root.GetComponent<CanvasGroup>()) throw Error(definition, "根节点缺少 CanvasGroup");
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                        throw Error(definition, "存在 Missing Script: " + child.name);
                if (used.TryGetValue(path, out var previous))
                    throw Error(definition, "与 '" + previous + "' 指向同一个资产: " + path);
                used.Add(path, definition.Key);
            }
        }

        private static string ResolveResource(UIDefinition definition)
        {
            string found = null;
            foreach (var path in AssetDatabase.GetAllAssetPaths())
            {
                int start = path.LastIndexOf("/Resources/", StringComparison.OrdinalIgnoreCase);
                if (start < 0 || AssetDatabase.IsValidFolder(path)) continue;
                string relative = path.Substring(start + "/Resources/".Length);
                relative = relative.Substring(0, relative.Length - Path.GetExtension(relative).Length);
                if (!string.Equals(relative, definition.ResourcePath, StringComparison.OrdinalIgnoreCase)) continue;
                if (found != null) throw Error(definition, "Resources 路径不唯一: " + found + " / " + path);
                found = path;
            }
            return found ?? throw Error(definition, "Resources 资源不存在: " + definition.ResourcePath);
        }

        private static ArgumentException Error(UIDefinition definition, string message) =>
            new ArgumentException($"[UI Catalog] Key='{definition.Key}': {message}");

        [MenuItem("Tools/SLG/Validate UI Catalogs")]
        public static void ValidateAll()
        {
            var guids = AssetDatabase.FindAssets("t:UICatalog", new[] { "Assets/_Project" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try { Validate(AssetDatabase.LoadAssetAtPath<UICatalog>(path)); }
                catch (Exception error) { throw new InvalidOperationException(path + ": " + error.Message, error); }
            }
            if (guids.Length == 0) throw new InvalidOperationException("No UI Catalog assets found.");
            Debug.Log($"[UI Catalog] Validation passed: {guids.Length} catalogs.");
        }
    }
}
