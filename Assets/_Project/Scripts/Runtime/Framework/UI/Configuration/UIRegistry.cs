using System;
using System.Collections.Generic;

namespace SLG.Framework.UI.Configuration
{
    /// <summary>启动时整体初始化；不提供逐条修改运行中目录的接口。</summary>
    public static class UIRegistry
    {
        private static Dictionary<string, UIDefinition> definitions = new(StringComparer.Ordinal);
        public static int Count => definitions.Count;

        public static void Initialize(UICatalog catalog)
        {
            if (!catalog) throw new ArgumentException("[UI Catalog] 未绑定目录资产");
            Initialize(catalog.CreateDefinitions());
        }

        /// <summary>供启动组装和独立测试使用；完整校验成功后才替换旧快照。</summary>
        public static void Initialize(IEnumerable<UIDefinition> source) => definitions = BuildSnapshot(source);
        public static void Validate(IEnumerable<UIDefinition> source) => BuildSnapshot(source);

        private static Dictionary<string, UIDefinition> BuildSnapshot(IEnumerable<UIDefinition> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var next = new Dictionary<string, UIDefinition>(StringComparer.Ordinal);
            var prefabs = new Dictionary<int, string>();
            var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in source)
            {
                if (definition == null) throw new ArgumentException("[UI Catalog] 定义不能为空");
                definition.Validate();
                if (next.ContainsKey(definition.Key))
                    throw new ArgumentException($"[UI Catalog] 重复 Key: '{definition.Key}'");
                if (definition.Source == UIResourceSource.DirectPrefab)
                {
                    int id = definition.Prefab.GetInstanceID();
                    if (prefabs.TryGetValue(id, out var previous))
                        throw new ArgumentException($"[UI Catalog] '{definition.Key}' 与 '{previous}' 重复引用同一 Prefab");
                    prefabs.Add(id, definition.Key);
                }
                else
                {
                    if (paths.TryGetValue(definition.ResourcePath, out var previous))
                        throw new ArgumentException($"[UI Catalog] '{definition.Key}' 与 '{previous}' 使用相同 Resources 路径");
                    paths.Add(definition.ResourcePath, definition.Key);
                }
                next.Add(definition.Key, definition);
            }
            return next;
        }

        public static UIDefinition GetRequired(string key)
        {
            if (key != null && definitions.TryGetValue(key, out var definition)) return definition;
            throw new KeyNotFoundException($"[UI Catalog] 未注册 UI Key '{key}'。请检查启动目录。");
        }
    }
}
