using System;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Interface
{
    /// <summary>
    /// A <see cref="RowList{TRow}"/> of buttons, each with a title and a second line, one of them chosen.
    /// </summary>
    internal sealed class VirtualList
    {
        private const float TEXT_MARGIN = 10f;

        private static readonly Color ROW_COLOR = new Color(0.13f, 0.14f, 0.18f);
        private static readonly Color ROW_HIGHLIGHTED_COLOR = new Color(0.22f, 0.26f, 0.36f);
        private static readonly Color ROW_PRESSED_COLOR = new Color(0.32f, 0.4f, 0.58f);
        private static readonly Color SELECTED_COLOR = new Color(0.27f, 0.42f, 0.7f);

        private readonly Font font;
        private readonly int titleSize;
        private readonly int detailSize;
        private readonly Action<int> picked;
        private readonly RowList<Row> list;

        private Func<int, (string Title, string Detail)> describe = _ => (string.Empty, string.Empty);

        /// <param name="parent">What the list fills; give it a LayoutElement for its height.</param>
        /// <param name="picked">Called with the index of a row that is clicked.</param>
        public VirtualList(Transform parent, Font font, float rowHeight, int titleSize, int detailSize, Action<int> picked)
        {
            this.font = font;
            this.titleSize = titleSize;
            this.detailSize = detailSize;
            this.picked = picked;

            RectTransform frame = UiKit.CreateRect("List", parent);
            frame.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            Root = frame;

            list = new RowList<Row>(frame, rowHeight, new Color(0.06f, 0.06f, 0.08f, 0.6f), CreateRow, Show);
        }

        public RectTransform Root { get; }

        /// <summary>The row drawn as chosen; -1 for none.</summary>
        public int Selected { get; private set; } = -1;

        /// <summary>Gives the list its entries: how many, and the two lines of each, asked only for rows in view.</summary>
        public void SetEntries(int entryCount, Func<int, (string Title, string Detail)> describeEntry)
        {
            describe = describeEntry;
            Selected = -1;
            list.SetCount(entryCount, false);
        }

        /// <summary>Draws a row as chosen, and scrolls it into view when asked.</summary>
        public void Select(int index, bool bringIntoView)
        {
            Selected = index;
            list.Invalidate();
            if (bringIntoView && index >= 0)
            {
                list.BringIntoView(index);
            }
        }

        /// <summary>Puts the rows in view where they belong; cheap when nothing changed. Call it once a frame.</summary>
        public void Refresh() => list.Refresh();

        private void Show(Row row, int index)
        {
            row.Index = index;
            (string title, string detail) = describe(index);
            row.Title.text = title;
            row.Detail.text = detail;
            row.Selection.enabled = index == Selected;
        }

        private Row CreateRow(RectTransform rect)
        {
            Image background = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            UiKit.ApplyButtonColors(button, background);
            ColorBlock colors = button.colors;
            colors.normalColor = ROW_COLOR;
            colors.highlightedColor = ROW_HIGHLIGHTED_COLOR;
            colors.selectedColor = ROW_COLOR;
            colors.pressedColor = ROW_PRESSED_COLOR;
            button.colors = colors;

            Image selection = UiKit.CreateImage("Selection", rect, SELECTED_COLOR, false);
            UiKit.Stretch(selection.rectTransform);
            selection.enabled = false;

            bool hasDetail = detailSize > 0;
            Text title = UiKit.CreateText("Title", rect, font, titleSize, UiKit.TEXT_COLOR,
                hasDetail ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(title.rectTransform, hasDetail ? 0.5f : 0f, 1f);
            Text detail = UiKit.CreateText("Detail", rect, font, Mathf.Max(detailSize, 1),
                UiKit.SECONDARY_TEXT_COLOR, TextAnchor.LowerLeft);
            Place(detail.rectTransform, 0f, 0.5f);
            detail.gameObject.SetActive(hasDetail);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            detail.horizontalOverflow = HorizontalWrapMode.Overflow;

            var row = new Row(title, detail, selection);
            button.onClick.AddListener(() => picked(row.Index));
            return row;
        }

        // Across the row, between two heights given as shares of it from the bottom.
        private static void Place(RectTransform rect, float bottom, float top)
        {
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = new Vector2(TEXT_MARGIN, 2f);
            rect.offsetMax = new Vector2(-TEXT_MARGIN, -2f);
        }

        private sealed class Row
        {
            public Row(Text title, Text detail, Image selection)
            {
                Title = title;
                Detail = detail;
                Selection = selection;
            }

            public Text Title { get; }
            public Text Detail { get; }
            public Image Selection { get; }
            public int Index { get; set; }
        }
    }
}
