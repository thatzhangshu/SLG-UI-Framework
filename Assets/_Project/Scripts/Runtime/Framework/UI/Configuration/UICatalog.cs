using System;
using System.Collections.Generic;
using UnityEngine;

namespace SLG.Framework.UI.Configuration
{
    [CreateAssetMenu(fileName = "UICatalog", menuName = "SLG/UI/Catalog")]
    public sealed class UICatalog : ScriptableObject
    {
        [SerializeField] private List<UICatalogEntry> entries = new();

        public IReadOnlyList<UIDefinition> CreateDefinitions()
        {
            if (entries == null) throw new ArgumentException($"Catalog '{name}': 条目列表为空");
            var result = new List<UIDefinition>();
            for (int i = 0; i < entries.Count; i++)
            {
                try
                {
                    if (entries[i] == null) throw new ArgumentException("条目为空");
                    result.Add(entries[i].ToDefinition());
                }
                catch (ArgumentException e)
                {
                    throw new ArgumentException($"Catalog '{name}' / 条目[{i}]: {e.Message}", e);
                }
            }
            return result.AsReadOnly();
        }
    }
}
