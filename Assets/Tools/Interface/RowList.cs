using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// A scrolling list of any length that makes only the rows in view: they are moved and shown anew as the list
    /// scrolls, so thousands of entries cost no more than a screenful. What a row is made of is its user's.
    /// </summary>
    internal sealed class RowList<TRow>
        where TRow : class
    {
        private const float SCROLL_SENSITIVITY = 40f;
        private const float ROW_GAP = 2f;

        private readonly float rowHeight;
        private readonly Func<RectTransform, TRow> create;
        private readonly Action<TRow, int> show;
        private readonly RectTransform viewport;
        private readonly RectTransform content;
        private readonly List<(RectTransform Rect, TRow Row)> rows = new List<(RectTransform, TRow)>();

        private int count;
        private int firstShown = -1;
        private bool isStale = true;

        /// <param name="parent">What the list fills.</param>
        /// <param name="create">Makes a row in the rect given.</param>
        /// <param name="show">Shows the entry of this index in a row.</param>
        public RowList(
            RectTransform parent, float rowHeight, Color background, Func<RectTransform, TRow> create,
            Action<TRow, int> show)
        {
            this.rowHeight = rowHeight;
            this.create = create;
            this.show = show;

            viewport = UiKit.CreateRect("Viewport", parent);
            UiKit.Stretch(viewport);
            // Takes the wheel over the gaps too.
            viewport.gameObject.AddComponent<Image>().color = background;
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiKit.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var scroll = parent.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = SCROLL_SENSITIVITY;
            scroll.inertia = false;
            scroll.onValueChanged.AddListener(_ => isStale = true);
            Scroll = scroll;
        }

        public ScrollRect Scroll { get; }

        /// <summary>Gives the list its number of entries, and has them shown anew.</summary>
        /// <param name="keepsPlace">Whether it stays scrolled where it is, as far as there is still a list there.</param>
        public void SetCount(int entries, bool keepsPlace)
        {
            count = entries;
            content.sizeDelta = new Vector2(0f, count * rowHeight);
            float lowest = Mathf.Max(0f, count * rowHeight - viewport.rect.height);
            content.anchoredPosition =
                new Vector2(0f, keepsPlace ? Mathf.Min(content.anchoredPosition.y, lowest) : 0f);
            isStale = true;
        }

        /// <summary>Has the rows in view shown anew.</summary>
        public void Invalidate() => isStale = true;

        public void BringIntoView(int index)
        {
            float top = index * rowHeight;
            float height = viewport.rect.height;
            float at = content.anchoredPosition.y;
            if (top < at)
            {
                at = top;
            }
            else if (top + rowHeight > at + height)
            {
                at = top + rowHeight - height;
            }

            content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, at));
        }

        /// <summary>Puts the rows in view where they belong; cheap when nothing changed. Call it once a frame.</summary>
        public void Refresh()
        {
            int needed = Mathf.CeilToInt(viewport.rect.height / rowHeight) + 1;
            while (rows.Count < needed)
            {
                RectTransform rect = UiKit.CreateRect($"Row {rows.Count}", content);
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(0f, rowHeight - ROW_GAP);
                rows.Add((rect, create(rect)));
                isStale = true;
            }

            int first = Mathf.Max(0, Mathf.FloorToInt(content.anchoredPosition.y / rowHeight));
            if (!isStale && first == firstShown)
            {
                return;
            }

            firstShown = first;
            isStale = false;
            for (int slot = 0; slot < rows.Count; slot++)
            {
                (RectTransform rect, TRow row) = rows[slot];
                int index = first + slot;
                bool isShown = index < count && slot < needed;
                rect.gameObject.SetActive(isShown);
                if (isShown)
                {
                    rect.anchoredPosition = new Vector2(0f, -index * rowHeight);
                    show(row, index);
                }
            }
        }
    }
}
