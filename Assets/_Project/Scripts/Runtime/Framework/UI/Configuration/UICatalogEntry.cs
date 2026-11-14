using System;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;
using UnityEngine;

namespace SLG.Framework.UI.Configuration
{
    /// <summary>仅用于资产编辑；运行时使用它生成的不可变 UIDefinition。</summary>
    [Serializable]
    public sealed class UICatalogEntry
    {
        [SerializeField] private string key;
        [SerializeField] private UIResourceSource source;
        [SerializeField] private UIBase prefab;
        [SerializeField] private string resourcePath;
        [SerializeField] private UIType type = UIType.Panel;
        [SerializeField] private UILayer layer = UILayer.Panel;
        [SerializeField] private UIInstancePolicy instancePolicy;
        [SerializeField] private UICachePolicy cachePolicy;
        [SerializeField] private bool closeByMask;
        [SerializeField] private UIBackPolicy backPolicy;

        public UIDefinition ToDefinition() => new UIDefinition(key, source, prefab, resourcePath,
            type, layer, instancePolicy, cachePolicy, closeByMask, backPolicy);
    }
}
