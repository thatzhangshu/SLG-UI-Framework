namespace SLG.Framework.UI.Configuration
{
    public enum UIResourceSource { DirectPrefab, Resources }
    public enum UIInstancePolicy { Single, Multiple }
    public enum UICachePolicy { Retain, DestroyOnClose }
    // A1 只定义基础返回权限；不包含 A4 的拦截、队列或跨作用域导航。
    public enum UIBackPolicy { Default, Block }
}
