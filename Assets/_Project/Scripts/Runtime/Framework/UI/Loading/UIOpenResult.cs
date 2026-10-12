using SLG.Framework.UI.Base;

namespace SLG.Framework.UI.Loading
{
    public enum UIOpenStatus { Success, Cancelled, Failed }

    public sealed class UIOpenResult<T> where T : UIBase
    {
        public UIOpenStatus Status { get; private set; }
        public T UI { get; private set; }
        public string Error { get; private set; }
        public static UIOpenResult<T> Success(T ui) => new() { Status = UIOpenStatus.Success, UI = ui };
        public static UIOpenResult<T> Cancelled() => new() { Status = UIOpenStatus.Cancelled };
        public static UIOpenResult<T> Failed(string error) => new() { Status = UIOpenStatus.Failed, Error = error };
    }
}
