using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Overdue.Tools.Interface.Style;

namespace Overdue.Tools.Interface
{
    /// <summary>One entry of an <see cref="ItemList"/>.</summary>
    internal sealed class ItemEntry
    {
        public string Name { get; set; }

        public string Detail { get; set; }

        /// <summary>A word or a number at the right of the name.</summary>
        public string Tag { get; set; }

        /// <summary>Whether the entry is the one chosen, or worn.</summary>
        public bool IsChosen { get; set; }

        public bool IsWarning { get; set; }
    }

    /// <summary>A scrolling list of things by name, each row clicked as a whole and with buttons of its own.</summary>
    internal sealed class ItemList
    {
        private const float ROW_HEIGHT = 54f;
        private const float BUTTON_SIZE = 32f;
        private const float GAP = 6f;
        private const float PAD = 12f;
        private const float SCROLLBAR = 8f;

        private readonly DebugKit kit;
        private readonly float width;
        private readonly float tagWidth;
        private readonly string help;
        private readonly Action<int> clicked;
        private readonly (string Label, float Width, bool Repeats, string Help, Action<int> Do)[] buttons;
        private readonly RowList<Row> list;
        private readonly Text nothing;
        private IReadOnlyList<ItemEntry> entries = Array.Empty<ItemEntry>();

        /// <param name="help">What a click on a row does; the entry's whole text is told with it.</param>
        /// <param name="buttons">Those of each row; one that repeats goes on while it is held, and is square.</param>
        public ItemList(
            DebugKit kit, Transform parent, float x, float y, float width, float height, float tagWidth, string help,
            Action<int> clicked, params (string Label, float Width, bool Repeats, string Help, Action<int> Do)[] buttons)
        {
            this.kit = kit;
            this.tagWidth = tagWidth;
            this.help = help;
            this.clicked = clicked;
            this.buttons = buttons;
            this.width = width - SCROLLBAR - 4f;
            RectTransform frame = UiKit.CreateRect("List", parent);
            Place(frame, x, y, width, height);
            RectTransform rows = UiKit.CreateRect("Rows", frame);
            Place(rows, 0f, 0f, this.width, height);
            list = new RowList<Row>(rows, ROW_HEIGHT, Color.clear, CreateRow, Show);
            nothing = kit.Label(frame, string.Empty, 16, TEXT_FAINT, 0f, 0f, this.width, 80f,
                alignment: TextAnchor.MiddleCenter);
            AddScrollbar(frame, height);
        }

        public void Set(IReadOnlyList<ItemEntry> shown, bool keepsPlace, string whenEmpty)
        {
            entries = shown;
            nothing.text = shown.Count == 0 ? whenEmpty : string.Empty;
            list.SetCount(shown.Count, keepsPlace);
        }

        /// <summary>Puts the rows where they belong, once a frame.</summary>
        public void Tick() => list.Refresh();

        private void AddScrollbar(RectTransform frame, float height)
        {
            Image track = Shape("Scrollbar", frame, FIELD, kit.Circle, SCROLLBAR / 2f);
            Place(track.rectTransform, width + 4f, 0f, SCROLLBAR, height);
            Image handle = Shape("Handle", track.transform, Color.white, kit.Circle, SCROLLBAR / 2f);
            Inset(handle.rectTransform, 0f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            DebugKit.Quiet(bar);
            Tint(bar, handle, LINE_STRONG, TEXT_FAINT, CYAN, LINE_STRONG);
            bar.handleRect = handle.rectTransform;
            bar.direction = Scrollbar.Direction.BottomToTop;
            list.Scroll.verticalScrollbar = bar;
            list.Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        private Row CreateRow(RectTransform rect)
        {
            const float HEIGHT = ROW_HEIGHT - 2f;
            var row = new Row();
            row.Edge = Shape("Edge", rect, LINE, kit.Rounded, DebugKit.CORNER);
            Inset(row.Edge.rectTransform, 0f);
            Image back = Shape("Row", row.Edge.transform, Color.white, kit.Rounded, DebugKit.CORNER - 1f);
            Inset(back.rectTransform, 1f);
            var button = back.gameObject.AddComponent<Button>();
            DebugKit.Quiet(button);
            Tint(button, back, RAISED, RAISED_HOVER, LINE, RAISED);
            button.onClick.AddListener(() => clicked(row.Index));
            kit.Help(back.gameObject, () => row.Index < entries.Count
                ? $"{help} {entries[row.Index].Name}: {entries[row.Index].Detail}"
                : help);

            float right = width - PAD;
            foreach ((string label, float size, bool repeats, string told, Action<int> act) in buttons.Reverse())
            {
                right -= size;
                float top = (HEIGHT - BUTTON_SIZE) / 2f;
                if (repeats)
                {
                    kit.Stepper(rect, label, right, top, size, told, () => act(row.Index));
                }
                else
                {
                    kit.Button(rect, label, right, top, size, told, () => act(row.Index), BUTTON_SIZE);
                }

                right -= GAP;
            }

            row.Tag = kit.Label(rect, string.Empty, 15, TEXT_MUTED, right - tagWidth, 0f, tagWidth - 4f, HEIGHT,
                alignment: TextAnchor.MiddleRight);
            float textWidth = right - tagWidth - PAD;
            row.Name = kit.Label(rect, string.Empty, 17, TEXT, PAD, 5f, textWidth, 24f, FontStyle.Bold);
            row.Detail = kit.Label(rect, string.Empty, 13, TEXT_MUTED, PAD, 28f, textWidth, 19f);
            return row;
        }

        private void Show(Row row, int index)
        {
            ItemEntry entry = entries[index];
            row.Index = index;
            DebugKit.Fit(row.Name, entry.Name);
            DebugKit.Fit(row.Detail, entry.Detail);
            row.Tag.text = entry.Tag;
            row.Tag.color = entry.IsWarning ? ERROR : entry.IsChosen ? CYAN : TEXT_MUTED;
            row.Edge.color = entry.IsChosen ? CYAN : LINE;
        }

        private sealed class Row
        {
            public Image Edge;
            public Text Name;
            public Text Detail;
            public Text Tag;
            public int Index;
        }
    }
}
