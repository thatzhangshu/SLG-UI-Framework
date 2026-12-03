using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Loading;
using SLG.Framework.UI.Lists;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Data;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Shared.UI;

namespace SLG.Game.Features.Mail.UI
{
    using System;
    using TMPro;
    using Unity.Profiling;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Fixed-height recycling list. Layout comes from the prefab; only positions/data change at runtime.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "MailPanel")]
    public class MailPanel : UIPanelBase
    {
        [SerializeField] private MailItem mailItemPrefab;
        [SerializeField] private ScrollRect mailScrollRect;
        [SerializeField] private Button btnBack;
        [SerializeField] private TMP_Text txtSummary;
        [SerializeField] private GameObject emptyState;
        [SerializeField, Min(1)] private float rowHeight = 104;
        [SerializeField, Min(0)] private float rowSpacing = 8;
        [SerializeField, Min(0)] private int bufferRows = 2;
        [SerializeField] private bool virtualized = true;
        private VirtualRowList<MailItem, int> rows;
        private System.Threading.CancellationTokenSource openLifetime;
        private bool subscribed, summaryDirty;
        private int displayedCount = -1, displayedUnread = -1;
        private Action<MailData> click;
        private static readonly ProfilerMarker refreshMarker = new("SLG.Mail.Refresh");
        public int ActiveItemCount => rows?.ActiveCount ?? 0;
        public int PooledItemCount => rows?.TotalCount ?? 0;
        public int BindCount => rows?.BindCount ?? 0;
        public bool Virtualized => virtualized;

        protected override void OnCreate()
        {
            click = OnClickMail;
            if (btnBack) btnBack.onClick.AddListener(Back);
            if (!mailScrollRect) mailScrollRect = GetComponentInChildren<ScrollRect>(true);
            rows = new VirtualRowList<MailItem, int>(mailScrollRect, mailItemPrefab, rowHeight, rowSpacing,
                bufferRows, () => MailDataManager.Count, i => MailDataManager.GetAt(i).MailId,
                MailDataManager.IndexOf, (item, i) => item.SetData(MailDataManager.GetAt(i), click), virtualized);
        }
        protected override void OnEnter(object data)
        {
            openLifetime?.Dispose();
            openLifetime = new System.Threading.CancellationTokenSource();
            if (!subscribed)
            {
                MailDataManager.Changed += Changed;
                subscribed = true;
            }
            rows.Activate();
            RefreshSummary();
        }
        protected override void OnClosed()
        {
            Unsubscribe();
            rows.Deactivate();
        }
        protected override void OnClosing() { openLifetime?.Cancel(); }
        protected override void OnDispose()
        {
            Unsubscribe();
            if (btnBack) btnBack.onClick.RemoveListener(Back);
            rows?.Dispose();
            rows = null;
        }
        private void Unsubscribe()
        {
            if (!subscribed) return;
            openLifetime?.Cancel();
            openLifetime?.Dispose();
            openLifetime = null;
            MailDataManager.Changed -= Changed;
            subscribed = false;
        }
        private void Back() => UIManager.Instance.Back();
        private void Changed(MailChange change)
        {
            summaryDirty = true;
            if (change.Kind == MailChangeKind.Update) rows.RefreshRow(change.Id);
            else rows.RefreshStructure(change.Kind == MailChangeKind.Reset);
        }

        private void LateUpdate()
        {
            if (!IsOpen) return;
            using (refreshMarker.Auto())
            {
                rows.Tick();
                if (summaryDirty) RefreshSummary();
            }
        }

        public void SetVirtualized(bool enabled)
        {
            virtualized = enabled;
            rows?.SetVirtualized(enabled);
        }

        private void RefreshSummary()
        {
            int count = MailDataManager.Count;
            int unread = MailDataManager.GetUnreadCount();
            if (txtSummary && (displayedCount != count || displayedUnread != unread))
            {
                txtSummary.text = $"共 {count} 封 · 未读 {unread}";
                displayedCount = count; displayedUnread = unread;
            }
            if (emptyState) emptyState.SetActive(count == 0);
            summaryDirty = false;
        }
        private async void OnClickMail(MailData mail)
        {
            int id = mail.MailId;
            var manager = UIManager.Instance;
            if (openLifetime == null) return;
            var result = await manager.OpenUIAsync<MailDetailPopup>(UIKeys.MailDetailPopup, id, openLifetime.Token);
            if (manager && GameUIService.Instance && result.Status == UIOpenStatus.Failed) GameUIService.Instance.ShowToast("加载失败，请重试");
        }
    }
}
