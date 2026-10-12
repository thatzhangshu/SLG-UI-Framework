using SLG.Framework.UI.Core;
using SLG.Game.Shared.UI.Dialogs;
using SLG.Game.Shared.UI.Toasts;

namespace SLG.Game.Shared.UI
{
    using System;
    using UnityEngine;

    /// <summary>Scene-owned project dialogs. Framework UIManager knows nothing about their concrete types.</summary>
    public sealed class GameUIService : MonoBehaviour
    {
        public static GameUIService Instance { get; private set; }
        [SerializeField] private Toast toastPrefab;
        [SerializeField] private ConfirmPopup confirmPopupPrefab;
        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(this); return; }
            Instance = this;
        }
        public void ShowToast(string message, float duration = 1.5f)
        {
            if (UIManager.Instance && toastPrefab)
                UIManager.Instance.OpenUI(toastPrefab, new ToastData(message, duration));
        }
        public void ShowConfirm(ConfirmPopupData data)
        {
            if (UIManager.Instance && confirmPopupPrefab) UIManager.Instance.OpenUI(confirmPopupPrefab, data);
        }
        public void ShowConfirm(string title, string content, Action onConfirm = null, Action onCancel = null,
            string confirmText = "确认", string cancelText = "取消") =>
            ShowConfirm(new ConfirmPopupData(title, content, onConfirm, onCancel, confirmText, cancelText));
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
