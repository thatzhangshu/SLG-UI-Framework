namespace SLG.Framework.UI.Configuration
{
    using System;
    using System.Collections.Generic;

    /// <summary>Generic UI definitions. The application owns registration and resource paths.</summary>
    public static class UIRegistry
    {
        private static readonly Dictionary<string, UIDefinition> definitions = new();
        public static int Count => definitions.Count;
        public static void Clear() => definitions.Clear();
        public static void Register(UIDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Name) || string.IsNullOrWhiteSpace(definition.PrefabPath))
                throw new ArgumentException("UI definition requires a key and resource path.");
            if (definitions.ContainsKey(definition.Name))
                throw new InvalidOperationException("Duplicate UI key: " + definition.Name);
            definitions.Add(definition.Name, definition);
        }
        public static UIDefinition GetConfig(string key) =>
            key != null && definitions.TryGetValue(key, out var definition) ? definition : null;
    }
}
