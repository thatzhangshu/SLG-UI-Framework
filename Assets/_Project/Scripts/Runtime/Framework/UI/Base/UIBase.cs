using SLG.Framework.UI.Core;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Layers;

namespace SLG.Framework.UI.Base
{
    using System;
    using System.Collections;
    using UnityEngine;

    /// <summary>Manager owns transitions; subclasses own bindings. Dispose is idempotent.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "UIBase")]
    public class UIBase : MonoBehaviour
    {
        public UIDefinition Definition { get; private set; }
        public UIType Type => Definition.Type;
        public UILayer Layer => Definition.Layer;
        public bool IsSingleton => Definition.InstancePolicy == UIInstancePolicy.Single;
        public bool ShouldCache => Definition.CachePolicy == UICachePolicy.Retain;
        public bool CanCloseByMask => Definition.CloseByMask;
        public bool CanCloseByBack => Definition.BackPolicy == UIBackPolicy.Default;
        internal void ApplyDefinition(UIDefinition definition)
        {
            if (Definition != null) throw new InvalidOperationException("UI definition is already assigned.");
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }
        [SerializeField] private float openAnimationDuration = .15f;
        [SerializeField] private float closeAnimationDuration = .12f;
        [SerializeField] private bool useScaleAnimation = true;
        [SerializeField] private bool blockRaycastsWhenVisible = true;
        [SerializeField] private bool interactableWhenVisible = true;
        public bool NeedPlayOpenAnimation = true;
        public bool IsInitialized { get; private set; }
        public bool IsVisible => IsOpen && !covered;
        public bool IsOpen => State == UIState.Opening || State == UIState.Opened || State == UIState.Closing;
        public bool IsDisposed => State == UIState.Disposed;
        public bool IsAnimating => State == UIState.Opening || State == UIState.Closing;
        public UIState State { get; private set; } = UIState.Closed;
        public event Action<UIBase> Disposed;
        private CanvasGroup group;
        private Coroutine animationRoutine;
        private Vector3 originalScale;
        private bool scaleCaptured, inputAllowed = true, covered;
        private int transition;
        // Creation belongs to the instance; entering and closing belong to one open round.
        protected virtual void OnCreate() { }
        protected virtual void OnEnter(object data) { }
        protected virtual void OnRefresh(object data) { }
        protected virtual void OnClosing() { }
        protected virtual void OnClosed() { }
        protected virtual void OnDispose() { }

        private void EnsureCanvasGroup()
        {
            if (!group) group = GetComponent<CanvasGroup>();
            if (scaleCaptured) return;
            originalScale = transform.localScale;
            scaleCaptured = true;
        }

        internal void Open(object data, Action completed)
        {
            if (IsDisposed) return;
            if (State == UIState.Opening || State == UIState.Opened)
            {
                OnRefresh(data);
                return;
            }

            CancelAnimation();
            int version = transition;
            State = UIState.Opening;
            gameObject.SetActive(true);
            if (transition != version) return;
            if (!IsInitialized)
            {
                IsInitialized = true;
                OnCreate();
                if (transition != version) return;
            }
            OnEnter(data);
            // A data hook can synchronously reject the request or start a new round.
            if (transition == version) Animate(true, completed);
        }

        internal void Close(Action completed)
        {
            if (!IsOpen || State == UIState.Closing) return;
            CancelAnimation();
            int version = transition;
            State = UIState.Closing;
            ApplyInput();
            try { OnClosing(); }
            finally
            {
                if (transition == version) Animate(false, completed);
            }
        }

        private void Animate(bool opening, Action completed)
        {
            EnsureCanvasGroup();
            ApplyInput();
            float duration = NeedPlayOpenAnimation ? (opening ? openAnimationDuration : closeAnimationDuration) : 0;
            if (duration <= 0 || !gameObject.activeInHierarchy) { Finish(opening, completed); return; }
            animationRoutine = StartCoroutine(Tween(opening, duration, transition, completed));
        }
        private IEnumerator Tween(bool opening, float duration, int version, Action completed)
        {
            float from = group.alpha, time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                group.alpha = covered ? 0 : Mathf.Lerp(from, opening ? 1 : 0, t);
                if (useScaleAnimation && Type == UIType.Popup)
                    transform.localScale = originalScale * Mathf.Lerp(opening ? .96f : 1, opening ? 1 : .96f, t);
                yield return null;
            }
            if (transition == version && !IsDisposed) Finish(opening, completed);
        }
        private void Finish(bool opening, Action completed)
        {
            animationRoutine = null;
            group.alpha = opening && !covered ? 1 : 0;
            transform.localScale = originalScale;
            State = opening ? UIState.Opened : UIState.Closed;
            ApplyInput();
            if (opening)
            {
                completed?.Invoke();
                return;
            }
            int version = transition;
            try
            {
                gameObject.SetActive(false);
                if (transition == version) OnClosed();
            }
            finally
            {
                // Closing callbacks can reopen the same instance before cache admission.
                if (transition == version) completed?.Invoke();
            }
        }
        internal void SetPresentation(bool allowInput, bool hide)
        {
            inputAllowed = allowInput;
            covered = hide;
            EnsureCanvasGroup();
            if (!IsAnimating) group.alpha = IsOpen && !hide ? 1 : 0;
            ApplyInput();
        }
        private void ApplyInput()
        {
            if (!group) return;
            group.interactable = inputAllowed && !covered && State == UIState.Opened && interactableWhenVisible;
            group.blocksRaycasts = inputAllowed && !covered && State != UIState.Closed &&
                                   State != UIState.Disposed && blockRaycastsWhenVisible;
        }
        private void CancelAnimation()
        {
            transition++;
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null;
        }
        public void Dispose()
        {
            if (IsDisposed) return;
            CancelAnimation();
            State = UIState.Disposed;
            StopAllCoroutines();
            try { OnDispose(); }
            finally
            {
                IsInitialized = false;
                ApplyInput();
                Disposed?.Invoke(this);
                Disposed = null;
            }
        }
        protected virtual void OnDestroy() { Dispose(); }
    }
}
