using SLG.Framework.UI.Core;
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
        public UIType uiType;
        public UILayer uiLayer;
        [SerializeField] private float openAnimationDuration = .15f;
        [SerializeField] private float closeAnimationDuration = .12f;
        [SerializeField] private bool useScaleAnimation = true;
        [SerializeField] private bool blockRaycastsWhenVisible = true;
        [SerializeField] private bool interactableWhenVisible = true;
        public bool IsSingleton = true;
        public bool ShouldCache = true;
        public bool CanCloseByMask = true;
        public bool NeedPlayOpenAnimation = true;
        public bool IsInitialized { get; private set; }
        public bool IsVisible { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsDisposed => State == UIState.Disposed;
        public bool IsAnimating => State == UIState.Opening || State == UIState.Closing;
        public UIState State { get; private set; } = UIState.Closed;
        public event Action<UIBase> Disposed;
        private CanvasGroup group;
        private Coroutine animationRoutine;
        private Vector3 originalScale;
        private bool scaleCaptured, inputAllowed = true, covered;
        private int transition;
        public virtual void OnInit() { IsInitialized = true; }
        public virtual void OnOpen() { if (!IsInitialized) OnInit(); IsOpen = true; OnShow(); }
        public virtual void OnOpen(object data) { OnOpen(); }
        public virtual void OnRefresh(object data) { }
        public virtual void OnShow() { IsVisible = true; gameObject.SetActive(true); }
        public virtual void OnClose() { IsOpen = false; OnHide(); }
        public virtual void OnHide() { IsVisible = false; gameObject.SetActive(false); }
        public void EnsureCanvasGroup()
        {
            if (!group) group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            if (!scaleCaptured) { originalScale = transform.localScale; scaleCaptured = true; }
        }
        internal void Open(object data, Action completed)
        {
            if (IsDisposed) return;
            bool firstOpen = !IsOpen;
            CancelAnimation();
            gameObject.SetActive(true);
            State = UIState.Opening;
            if (firstOpen) OnOpen(data); else OnRefresh(data);
            if (State != UIState.Opening) return; // A data hook may reject/close the UI.
            Animate(true, completed);
        }
        internal void Close(Action completed)
        {
            if (IsDisposed || State == UIState.Closed || State == UIState.Closing) return;
            CancelAnimation();
            State = UIState.Closing;
            OnClosing();
            if (State != UIState.Closing) return;
            Animate(false, () => { OnClose(); if (State == UIState.Closed) completed?.Invoke(); });
        }
        public void PlayOpenAnimation(Action onComplete = null) { Animate(true, onComplete); }
        public void PlayCloseAnimation(Action onComplete) { Animate(false, onComplete); }
        private void Animate(bool opening, Action completed)
        {
            EnsureCanvasGroup();
            CancelAnimation();
            State = opening ? UIState.Opening : UIState.Closing;
            ApplyInput();
            int version = transition;
            float duration = NeedPlayOpenAnimation ? (opening ? openAnimationDuration : closeAnimationDuration) : 0;
            if (duration <= 0 || !gameObject.activeInHierarchy) { Finish(opening, completed); return; }
            animationRoutine = StartCoroutine(Tween(opening, duration, version, completed));
        }
        private IEnumerator Tween(bool opening, float duration, int version, Action completed)
        {
            float from = group.alpha, time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                group.alpha = covered ? 0 : Mathf.Lerp(from, opening ? 1 : 0, t);
                if (useScaleAnimation && uiType == UIType.Popup)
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
            completed?.Invoke();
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
                IsInitialized = IsVisible = IsOpen = false;
                ApplyInput();
                Disposed?.Invoke(this);
                Disposed = null;
            }
        }
        protected virtual void OnDispose() { }
        /// <summary>Cancel work immediately when closing begins, before the closing animation.</summary>
        protected virtual void OnClosing() { }
        protected virtual void OnDestroy() { Dispose(); }
    }
}
