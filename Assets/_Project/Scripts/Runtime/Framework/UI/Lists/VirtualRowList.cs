using System;
using System.Collections.Generic;
using SLG.Framework.UI.Pooling;
using UnityEngine;
using UnityEngine.UI;

namespace SLG.Framework.UI.Lists
{
    /// <summary>Owns the rows and scroll listener of one vertical, fixed-height list.</summary>
    public sealed class VirtualRowList<TRow, TKey> : IDisposable where TRow : Component
    {
        private readonly ScrollRect scroll;
        private readonly RectTransform content;
        private readonly UIItemPool<TRow> pool;
        private readonly Func<int> countRows;
        private readonly Func<int, TKey> keyAt;
        private readonly Func<TKey, int> indexOf;
        private readonly Action<TRow, int> bind;
        private readonly Dictionary<int, TRow> visible = new();
        private readonly List<int> expired = new();
        private readonly HashSet<TKey> changed = new();
        private readonly float height, spacing, paddingTop, paddingBottom;
        private readonly int buffer;
        private bool active, disposed, dirty, structural, reset, hasAnchor;
        private TKey anchor;
        private int anchorRow;
        private float anchorOffset, viewportHeight;

        public int ActiveCount => pool.ActiveCount;
        public int TotalCount => pool.TotalCount;
        public int BindCount { get; private set; }
        public bool Virtualized { get; private set; }

        public VirtualRowList(ScrollRect scroll, TRow prefab, float height, float spacing,
            int buffer, Func<int> countRows, Func<int, TKey> keyAt, Func<TKey, int> indexOf,
            Action<TRow, int> bind, bool virtualized = true, float paddingTop = 0, float paddingBottom = 0)
        {
            this.scroll = scroll;
            content = scroll.content;
            pool = new UIItemPool<TRow>(prefab, content);
            this.height = Mathf.Max(1, height);
            this.spacing = Mathf.Max(0, spacing);
            this.buffer = Mathf.Max(0, buffer);
            this.paddingTop = Mathf.Max(0, paddingTop);
            this.paddingBottom = Mathf.Max(0, paddingBottom);
            this.countRows = countRows;
            this.keyAt = keyAt;
            this.indexOf = indexOf;
            this.bind = bind;
            Virtualized = virtualized;
        }

        public void Activate()
        {
            if (disposed) throw new ObjectDisposedException(GetType().Name);
            if (active) return;
            active = true;
            scroll.onValueChanged.AddListener(OnScroll);
            RefreshStructure();
            Tick();
        }

        public void Deactivate()
        {
            if (!active) return;
            active = false;
            if (scroll) scroll.onValueChanged.RemoveListener(OnScroll);
            pool.ReleaseAll();
            visible.Clear();
            changed.Clear();
        }

        public void Dispose()
        {
            if (disposed) return;
            Deactivate();
            pool.Clear();
            disposed = true;
        }

        private void OnScroll(Vector2 position) => dirty = true;

        public void RefreshRow(TKey key)
        {
            changed.Add(key);
            dirty = true;
        }

        public void RefreshStructure(bool scrollToTop = false)
        {
            dirty = structural = true;
            reset |= scrollToTop;
        }

        public void SetVirtualized(bool enabled)
        {
            if (Virtualized == enabled) return;
            Virtualized = enabled;
            pool.ReleaseAll();
            pool.Trim(0);
            visible.Clear();
            RefreshStructure();
        }

        public void Tick()
        {
            if (!active) return;
            float viewport = Mathf.Max(1, scroll.viewport.rect.height);
            if (!Mathf.Approximately(viewportHeight, viewport))
            {
                viewportHeight = viewport;
                RefreshStructure();
            }
            if (!dirty) return;

            int count = countRows();
            float stride = height + spacing;
            float extent = paddingTop + count * stride - (count > 0 ? spacing : 0) + paddingBottom;
            float contentHeight = Mathf.Max(viewport, extent);
            float y = content.anchoredPosition.y;
            if (structural)
            {
                if (reset) y = 0;
                else if (hasAnchor && count > 0)
                {
                    int index = indexOf(anchor);
                    y = paddingTop + (index >= 0 ? index : Mathf.Min(anchorRow, count - 1)) * stride + anchorOffset;
                }
                y = Mathf.Clamp(y, 0, contentHeight - viewport);
                content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
            }

            float localY = Mathf.Clamp(y, 0, contentHeight - viewport) - paddingTop;
            int first = Virtualized ? Mathf.Max(0, Mathf.FloorToInt(localY / stride) - buffer) : 0;
            int end = Virtualized ? Mathf.Min(count, Mathf.CeilToInt((localY + viewport) / stride) + buffer) : count;
            expired.Clear();
            foreach (int index in visible.Keys)
                if (index < first || index >= end) expired.Add(index);
            foreach (int index in expired)
            {
                pool.Release(visible[index]);
                visible.Remove(index);
            }
            for (int index = first; index < end; index++)
            {
                bool acquired = !visible.TryGetValue(index, out var row);
                if (acquired)
                {
                    row = pool.Get();
                    visible.Add(index, row);
                    var rect = (RectTransform)row.transform;
                    rect.anchorMin = Vector2.up;
                    rect.anchorMax = Vector2.one;
                    rect.pivot = new Vector2(.5f, 1);
                    rect.sizeDelta = new Vector2(0, height);
                    rect.anchoredPosition = new Vector2(0, -paddingTop - index * stride);
                }
                if (acquired || structural || (changed.Count > 0 && changed.Contains(keyAt(index))))
                {
                    bind(row, index);
                    BindCount++;
                }
            }
            hasAnchor = count > 0;
            if (hasAnchor)
            {
                anchorRow = Mathf.Clamp(Mathf.FloorToInt(localY / stride), 0, count - 1);
                anchor = keyAt(anchorRow);
                anchorOffset = localY - anchorRow * stride;
            }
            else anchor = default;
            pool.Trim(Virtualized ? Mathf.Max(4, end - first) : 64);
            changed.Clear();
            dirty = structural = reset = false;
        }
    }
}
