using UnityEditor;
using UnityEngine;

namespace SLG.Editor.UI.Binding
{
    [FilePath("ProjectSettings/UIBindingSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class UIBindingSettings : ScriptableSingleton<UIBindingSettings>
    {
        [SerializeField] internal bool enabled = true;
        internal void SetEnabled(bool value) { enabled = value; Save(true); }
    }
}
