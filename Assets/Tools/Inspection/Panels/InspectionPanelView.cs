using System.Collections.Generic;
using System.Linq;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The panel at the side: a row for each group with its colour, name and count and the switches that show and
    /// highlight it, then the switch for what is probably interactive, and buttons for what is often wanted. It writes
    /// the settings; <see cref="Refresh"/> makes it show them.
    /// </summary>
    internal sealed class InspectionPanelView
    {
        public const float WIDTH = 448f;
        public const float MARGIN = 16f;
        private const float PADDING = 16f;
        private const float INNER_WIDTH = WIDTH - 2f * PADDING;
        private const float GAP = 8f;
        private const float BUTTON_HEIGHT = 34f;
        private const float SWATCH_SIZE = 14f;
        private const int HEADING_SIZE = 22;
        private const int COUNT_SIZE = 18;
        private const int LONGEST_NAME = 30;

        // The columns of a row, from its left edge.
        private const float NAME_LEFT = 24f;
        private const float COUNT_LEFT = 218f;
        private const float COUNT_WIDTH = 54f;
        private const float SHOW_LEFT = 282f;
        private const float SHOW_WIDTH = 52f;
        private const float HIGHLIGHT_LEFT = 334f;
        private const float HIGHLIGHT_WIDTH = INNER_WIDTH - HIGHLIGHT_LEFT;

        private const string INTERACTIVE = "Highlight probably interactive";
        private const string GUESS = "A guess from what is written in the map; it may be wrong. Marks shown groups only";

        private static readonly Color IDLE_MARK_COLOR = new Color(0.45f, 0.45f, 0.5f);

        private readonly InspectionSettings settings;
        private readonly PanelKit kit;
        private readonly Dictionary<SceneCategory, Row> rows = new Dictionary<SceneCategory, Row>();
        private readonly Text mapLine;
        private readonly Text interactiveNote;
        private readonly Toggle interactive;

        // With less room than this it scrolls.
        private readonly float contentHeight;

        public InspectionPanelView(Transform parent, InspectionSettings settings)
        {
            this.settings = settings;
            kit = new PanelKit("InspectionPanel", parent, PADDING) { Top = PADDING };
            AddLine("Title", "Inspect the map", HEADING_SIZE, Color.white, 30f, FontStyle.Bold);
            mapLine = AddLine("Map", string.Empty, PanelKit.NOTE_SIZE, UiKit.SECONDARY_TEXT_COLOR, 22f);
            kit.Top += GAP;
            AddColumnHeadings();
            bool isUnseenPart = false;
            foreach (SceneCategory category in InspectionSettings.Categories)
            {
                if (!isUnseenPart && !InspectionSettings.IsDrawnByGame(category))
                {
                    isUnseenPart = true;
                    AddLine("UnseenHeading", "Not drawn by the game", PanelKit.NOTE_SIZE, UiKit.SECONDARY_TEXT_COLOR, 26f,
                        FontStyle.Italic);
                }

                rows.Add(category, AddRow(category));
            }

            kit.Top += GAP;
            kit.AddText($"Label {INTERACTIVE}", INTERACTIVE, PanelKit.ROW_SIZE, UiKit.TEXT_COLOR, 0f, HIGHLIGHT_LEFT,
                PanelKit.ROW_HEIGHT);
            interactive = kit.AddSwitch(INTERACTIVE, HIGHLIGHT_LEFT, HIGHLIGHT_WIDTH, settings.HighlightsInteractive,
                isOn => settings.HighlightsInteractive = isOn);
            kit.Top += PanelKit.ROW_HEIGHT;
            interactiveNote = AddNote("InteractiveNote", string.Empty, 58f);
            kit.Top += GAP;
            kit.AddButton("Show all", 0f, 104f, BUTTON_HEIGHT, settings.ShowAll);
            kit.AddButton("Hide unseen", 112f, 140f, BUTTON_HEIGHT, settings.HideUnseen);
            kit.AddButton("Clear highlights", 260f, INNER_WIDTH - 260f, BUTTON_HEIGHT, settings.ClearHighlights);
            kit.Top += BUTTON_HEIGHT + GAP;
            AddNote("Help", "Point at a thing to see what it is. A left click on an exit goes to its map.", 40f);
            contentHeight = kit.Top + PADDING;
            kit.Content.sizeDelta = new Vector2(0f, contentHeight);
            UiKit.PlaceFromTopLeft(kit.Area, MARGIN, MARGIN, WIDTH, contentHeight);
        }

        public bool IsOpen
        {
            get => kit.Area.gameObject.activeSelf;
            set => kit.Area.gameObject.SetActive(value);
        }

        /// <summary>How high it is, as <see cref="FitHeight"/> last made it.</summary>
        public float Height => kit.Area.sizeDelta.y;

        public void FitHeight(float available)
        {
            var size = new Vector2(WIDTH, Mathf.Clamp(available, 0f, contentHeight));
            if (kit.Area.sizeDelta != size)
            {
                kit.Area.sizeDelta = size;
            }
        }

        public bool Contains(Vector2 screenPoint) =>
            IsOpen && RectTransformUtility.RectangleContainsScreenPoint(kit.Area, screenPoint, null);

        /// <summary>Shows the settings, and how many things of each group there are.</summary>
        public void Refresh(string mapName, IReadOnlyList<SceneItem> items)
        {
            ILookup<SceneCategory, SceneItem> groups = items.ToLookup(item => item.Category);
            mapLine.text = $"{TooltipContent.OneLine(mapName, LONGEST_NAME)}: {items.Count} things";
            foreach (KeyValuePair<SceneCategory, Row> entry in rows)
            {
                Row row = entry.Value;
                bool isShown = settings.IsShown(entry.Key);
                int count = groups[entry.Key].Count();
                row.Show.SetIsOnWithoutNotify(isShown);
                row.Highlight.SetIsOnWithoutNotify(settings.IsHighlighted(entry.Key));

                // A highlight kept on a hidden group does nothing until the group is shown again.
                row.Highlight.graphic.color = isShown ? UiKit.TEXT_COLOR : IDLE_MARK_COLOR;
                row.Count.text = count.ToString();
                row.Name.color = count == 0 ? UiKit.SECONDARY_TEXT_COLOR : UiKit.TEXT_COLOR;
            }

            interactive.SetIsOnWithoutNotify(settings.HighlightsInteractive);
            int all = items.Count(item => item.IsProbablyInteractive);
            int shown = items.Count(item => item.IsProbablyInteractive && settings.IsShown(item.Category));
            interactiveNote.text = $"{GUESS}: {shown} of {all} on this map.";
        }

        private Text AddLine(
            string name, string words, int size, Color color, float height, FontStyle style = FontStyle.Normal)
        {
            Text line = kit.AddText(
                name, words, size, color, 0f, INNER_WIDTH, height, TextAnchor.MiddleLeft, style);
            kit.Top += height;
            return line;
        }

        private Text AddNote(string name, string words, float height)
        {
            Text note = AddLine(name, words, PanelKit.NOTE_SIZE, UiKit.SECONDARY_TEXT_COLOR, height);
            note.alignment = TextAnchor.UpperLeft;
            return note;
        }

        private void AddColumnHeadings()
        {
            const float HEIGHT = 24f;
            void Add(string words, float left, float width, TextAnchor alignment) => kit.AddText(
                $"Heading {words}", words, PanelKit.NOTE_SIZE, UiKit.SECONDARY_TEXT_COLOR, left, width, HEIGHT, alignment);
            Add("Group", NAME_LEFT, 150f, TextAnchor.MiddleLeft);
            Add("Count", COUNT_LEFT, COUNT_WIDTH, TextAnchor.MiddleRight);
            Add("Show", SHOW_LEFT, SHOW_WIDTH, TextAnchor.MiddleCenter);
            Add("Highlight", HIGHLIGHT_LEFT, HIGHLIGHT_WIDTH, TextAnchor.MiddleCenter);
            kit.Top += HEIGHT;
        }

        private Row AddRow(SceneCategory category)
        {
            kit.AddSwatch($"Swatch {category}", InspectionColors.Of(category), SWATCH_SIZE);
            Text name = kit.AddText($"Name {category}", CategoryNames.Of(category), PanelKit.ROW_SIZE, UiKit.TEXT_COLOR,
                NAME_LEFT, COUNT_LEFT - NAME_LEFT, PanelKit.ROW_HEIGHT);
            Text count = kit.AddText($"Count {category}", string.Empty, COUNT_SIZE, UiKit.SECONDARY_TEXT_COLOR, COUNT_LEFT,
                COUNT_WIDTH, PanelKit.ROW_HEIGHT, TextAnchor.MiddleRight);
            Toggle show = kit.AddSwitch($"Show {category}", SHOW_LEFT, SHOW_WIDTH, settings.IsShown(category),
                isOn => settings.SetShown(category, isOn));
            Toggle highlight = kit.AddSwitch($"Highlight {category}", HIGHLIGHT_LEFT, HIGHLIGHT_WIDTH,
                settings.IsHighlighted(category), isOn => settings.SetHighlighted(category, isOn));
            kit.Top += PanelKit.ROW_HEIGHT;
            return new Row(name, count, show, highlight);
        }

        private readonly struct Row
        {
            public Row(Text name, Text count, Toggle show, Toggle highlight)
            {
                Name = name;
                Count = count;
                Show = show;
                Highlight = highlight;
            }

            public Text Name { get; }

            public Text Count { get; }

            public Toggle Show { get; }

            public Toggle Highlight { get; }
        }
    }
}
