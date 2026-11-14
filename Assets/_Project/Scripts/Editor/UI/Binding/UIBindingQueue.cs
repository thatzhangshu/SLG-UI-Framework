using System.Collections.Generic;
using UnityEditor;

namespace SLG.Editor.UI.Binding
{
    [FilePath("Library/SLG/UIBindingQueue.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class UIBindingQueue : ScriptableSingleton<UIBindingQueue>
    {
        public List<string> paths = new();
        public List<string> manifests = new();
        public List<string> errors = new();
        public bool rescanAll;
        public void Flush() => Save(true);
    }
}
