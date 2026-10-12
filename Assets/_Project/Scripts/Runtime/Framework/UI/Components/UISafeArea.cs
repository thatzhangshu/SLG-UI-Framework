namespace SLG.Framework.UI.Components
{
    using UnityEngine;

    /// <summary>Attach to a full-screen prefab root. Geometry responds only to resolution/safe-area changes.</summary>
    [RequireComponent(typeof(RectTransform))]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "UISafeArea")]
    public class UISafeArea : MonoBehaviour
    {
        private Rect previous;
        private Vector2 size;
        private void OnEnable() { Apply(); }
        private void Update()
        {
            if (previous != Screen.safeArea || size.x != Screen.width || size.y != Screen.height) Apply();
        }
        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            previous = Screen.safeArea;
            size = new Vector2(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = previous.min / size;
            rect.anchorMax = previous.max / size;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
