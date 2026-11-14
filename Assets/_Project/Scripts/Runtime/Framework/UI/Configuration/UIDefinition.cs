using System;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;

namespace SLG.Framework.UI.Configuration
{
    /// <summary>初始化后只读的 UI 定义；不保存实例状态或本次打开的数据。</summary>
    public sealed class UIDefinition
    {
        public string Key { get; }
        public UIResourceSource Source { get; }
        public UIBase Prefab { get; }
        public string ResourcePath { get; }
        public UIType Type { get; }
        public UILayer Layer { get; }
        public UIInstancePolicy InstancePolicy { get; }
        public UICachePolicy CachePolicy { get; }
        public bool CloseByMask { get; }
        public UIBackPolicy BackPolicy { get; }

        public UIDefinition(string key, UIResourceSource source, UIBase prefab, string resourcePath,
            UIType type, UILayer layer, UIInstancePolicy instancePolicy = UIInstancePolicy.Single,
            UICachePolicy cachePolicy = UICachePolicy.Retain, bool closeByMask = false,
            UIBackPolicy backPolicy = UIBackPolicy.Default)
        {
            Key = key; Source = source; Prefab = prefab; ResourcePath = resourcePath;
            Type = type; Layer = layer; InstancePolicy = instancePolicy; CachePolicy = cachePolicy;
            CloseByMask = closeByMask; BackPolicy = backPolicy;
            Validate();
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Key) || Key != Key.Trim()) Fail("Key 不能为空或含首尾空格");
            if (!Enum.IsDefined(typeof(UIResourceSource), Source) || !Enum.IsDefined(typeof(UIType), Type) ||
                !Enum.IsDefined(typeof(UILayer), Layer) || !Enum.IsDefined(typeof(UIInstancePolicy), InstancePolicy) ||
                !Enum.IsDefined(typeof(UICachePolicy), CachePolicy) || !Enum.IsDefined(typeof(UIBackPolicy), BackPolicy))
                Fail("策略枚举值无效");
            if (Source == UIResourceSource.DirectPrefab)
            {
                if (!Prefab || !string.IsNullOrEmpty(ResourcePath)) Fail("DirectPrefab 必须指定 Prefab，且 Resources 路径必须为空");
                ValidatePrefab(Prefab);
            }
            else
            {
                if (Prefab || string.IsNullOrWhiteSpace(ResourcePath)) Fail("Resources 必须指定路径，且不能同时直接引用 Prefab");
                if (ResourcePath != ResourcePath.Trim() || ResourcePath.Contains("\\") ||
                    ResourcePath.StartsWith("/") || ResourcePath.EndsWith("/") || ResourcePath.Contains("//") ||
                    ResourcePath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                    ResourcePath.StartsWith("Resources/", StringComparison.OrdinalIgnoreCase) ||
                    ResourcePath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ||
                    Array.Exists(ResourcePath.Split('/'), part => part == "." || part == ".."))
                    Fail("Resources 路径必须相对 Resources 目录，使用 / 且不含 .prefab 后缀");
            }
            UILayer expected = Type switch
            {
                UIType.HUD => UILayer.HUD,
                UIType.Panel => UILayer.Panel,
                UIType.Popup => UILayer.Popup,
                UIType.Toast => UILayer.Toast,
                UIType.World => UILayer.World,
                _ => throw new ArgumentOutOfRangeException()
            };
            if (Layer != expected) Fail($"A1 要求 {Type} 使用 {expected} 层，当前为 {Layer}");
            if (CloseByMask && Type != UIType.Popup) Fail("只有 Popup 可以启用遮罩关闭");
            if (Type != UIType.Panel && Type != UIType.Popup && BackPolicy != UIBackPolicy.Block)
                Fail("非 Panel/Popup 不参与返回导航，请使用 Block");
        }

        public void ValidatePrefab(UIBase prefab)
        {
            if (!prefab) Fail($"资源不存在或缺少 UIBase：{ResourcePath}");
            if (!(prefab.transform is UnityEngine.RectTransform) || prefab.GetComponents<UIBase>().Length != 1)
                Fail("UI 根节点必须有 RectTransform，且只能有一个 UIBase 派生组件");
        }

        private void Fail(string message) => throw new ArgumentException($"[UI Catalog] Key='{Key}': {message}");
    }
}
