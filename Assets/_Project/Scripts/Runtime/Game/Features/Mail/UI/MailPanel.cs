using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Loading;
using SLG.Framework.UI.Pooling;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Data;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Shared.UI;

namespace SLG.Game.Features.Mail.UI
{
    using System;
    using System.Collections.Generic;
    using TMPro;
    using Unity.Profiling;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Fixed-height recycling list. Layout comes from the prefab; only positions/data change at runtime.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "MailPanel")]
    public class MailPanel : UIPanelBase
    {
        [SerializeField] private RectTransform mailContentRoot;
        [SerializeField] private MailItem mailItemPrefab;
        [SerializeField] private ScrollRect mailScrollRect;
        [SerializeField] private Button btnBack;
        [SerializeField] private TMP_Text txtSummary;
        [SerializeField] private GameObject emptyState;
        [SerializeField, Min(1)] private float rowHeight = 104;
        [SerializeField, Min(0)] private float rowSpacing = 8;
        [SerializeField, Min(0)] private int bufferRows = 2;
        [SerializeField] private bool virtualized = true;
        private UIItemPool<MailItem> pool;
        private System.Threading.CancellationTokenSource openLifetime;
        private readonly Dictionary<int, MailItem> visible = new();
        private readonly List<int> releaseIndices = new();
        private readonly HashSet<int> dirtyIds = new();
        private bool subscribed, dirty, structural, resetPosition;
        private int anchorId, anchorIndex;
        private int displayedCount = -1, displayedUnread = -1;
        private float anchorOffset, viewportHeight;
        private Action<MailData> click;
        private static readonly ProfilerMarker refreshMarker = new("SLG.Mail.Refresh");
        public int ActiveItemCount => pool?.ActiveCount ?? 0;
        public int PooledItemCount => pool?.TotalCount ?? 0;
        public int BindCount { get; private set; }
        public bool Virtualized => virtualized;
        private float Stride => rowHeight + rowSpacing;

        public override void OnInit()
        {
            base.OnInit();
            click = OnClickMail;
            if (btnBack) btnBack.onClick.AddListener(Back);
            if (!mailScrollRect) mailScrollRect = GetComponentInChildren<ScrollRect>(true);
            pool = new UIItemPool<MailItem>(mailItemPrefab, mailContentRoot, 64);
        }
        public override void OnOpen()
        {
            base.OnOpen();
            if (!subscribed)
            {
                openLifetime = new System.Threading.CancellationTokenSource();
                MailDataManager.Changed += Changed;
                mailScrollRect.onValueChanged.AddListener(Scrolled);
                subscribed = true;
            }
            structural = dirty = true;
            Refresh();
        }
        public override void OnClose()
        {
            Unsubscribe(); ReleaseVisible();
            base.OnClose();
        }
        protected override void OnClosing() { openLifetime?.Cancel(); }
        public override void OnRefresh(object data)
        {
            if (openLifetime == null || openLifetime.IsCancellationRequested)
            {
                openLifetime?.Dispose();
                openLifetime = new System.Threading.CancellationTokenSource();
            }
        }
        protected override void OnDispose()
        {
            Unsubscribe();
            if (btnBack) btnBack.onClick.RemoveListener(Back);
            pool?.Clear(); pool = null; visible.Clear();
            base.OnDispose();
        }
        private void Unsubscribe()
        {
            if (!subscribed) return;
            openLifetime?.Cancel();
            openLifetime?.Dispose();
            openLifetime = null;
            MailDataManager.Changed -= Changed;
            if (mailScrollRect) mailScrollRect.onValueChanged.RemoveListener(Scrolled);
            subscribed = false;
        }
        private void Back() => UIManager.Instance.Back();
        private void Changed(MailChange change)
        {
            dirty = true;
            if (change.Kind == MailChangeKind.Update) dirtyIds.Add(change.Id);
            else
            {
                structural = true;
                if (change.Kind == MailChangeKind.Reset) resetPosition = true;
            }
        }
        private void Scrolled(Vector2 _) { dirty = true; }
        private void LateUpdate()
        {
            if (!IsOpen || !mailScrollRect || !mailScrollRect.viewport) return;
            float height = mailScrollRect.viewport.rect.height;
            if (!Mathf.Approximately(height, viewportHeight)) { viewportHeight = height; structural = dirty = true; }
            if (dirty) Refresh();
        }
        private void ReleaseVisible() { pool?.ReleaseAll(); visible.Clear(); dirtyIds.Clear(); }
        public void SetVirtualized(bool enabled)
        {
            if (virtualized == enabled) return;
            virtualized = enabled;
            ReleaseVisible();
            pool?.Trim(0);
            structural = dirty = true;
        }
        private void Refresh()
        {
            if (pool == null || !mailContentRoot || !mailScrollRect || !mailScrollRect.viewport) return;
            using (refreshMarker.Auto())
            {
                float height = Mathf.Max(1, mailScrollRect.viewport.rect.height);
                int count = MailDataManager.Count;
                float contentHeight = Mathf.Max(height, count * Stride - rowSpacing);
                if (structural)
                {
                    float y = mailContentRoot.anchoredPosition.y;
                    if (resetPosition) y = 0;
                    else if (anchorId != 0)
                    {
                        int newIndex = MailDataManager.IndexOf(anchorId);
                        y = (newIndex < 0 ? Mathf.Min(anchorIndex, Mathf.Max(0, count - 1)) : newIndex) * Stride + anchorOffset;
                    }
                    mailContentRoot.sizeDelta = new Vector2(0, contentHeight);
                    mailContentRoot.anchoredPosition = new Vector2(0, Mathf.Clamp(y, 0, contentHeight - height));
                }
                float scroll = Mathf.Clamp(mailContentRoot.anchoredPosition.y, 0, contentHeight - height);
                int first = virtualized ? Mathf.Max(0, Mathf.FloorToInt(scroll / Stride) - bufferRows) : 0;
                int last = virtualized ? Mathf.Min(count, Mathf.CeilToInt((scroll + height) / Stride) + bufferRows) : count;
                releaseIndices.Clear();
                foreach (var pair in visible)
                    if (pair.Key < first || pair.Key >= last) releaseIndices.Add(pair.Key);
                foreach (int index in releaseIndices) { pool.Release(visible[index]); visible.Remove(index); }
                for (int i = first; i < last; i++)
                {
                    MailData data = MailDataManager.GetAt(i);
                    bool acquired = !visible.TryGetValue(i, out var item);
                    if (acquired)
                    {
                        item = pool.Get();
                        visible.Add(i, item);
                        var rect = (RectTransform)item.transform;
                        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
                        rect.pivot = new Vector2(.5f, 1);
                        rect.sizeDelta = new Vector2(0, rowHeight);
                        rect.anchoredPosition = new Vector2(0, -i * Stride);
                    }
                    if (acquired || structural || dirtyIds.Contains(data.MailId))
                    { item.SetData(data, click); BindCount++; }
                }
                if (count > 0)
                {
                    anchorIndex = Mathf.Min(count - 1, Mathf.FloorToInt(scroll / Stride));
                    anchorId = MailDataManager.GetAt(anchorIndex).MailId;
                    anchorOffset = scroll - anchorIndex * Stride;
                }
                else anchorId = 0;
                int unread = MailDataManager.GetUnreadCount();
                if (txtSummary && (displayedCount != count || displayedUnread != unread))
                {
                    txtSummary.text = $"共 {count} 封 · 未读 {unread}";
                    displayedCount = count; displayedUnread = unread;
                }
                if (emptyState) emptyState.SetActive(count == 0);
                pool.Trim(virtualized ? Mathf.Max(4, last - first) : 64);
                structural = dirty = resetPosition = false;
                dirtyIds.Clear();
            }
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
