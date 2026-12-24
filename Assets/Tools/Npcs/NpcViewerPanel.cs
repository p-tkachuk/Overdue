using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Overdue.Tools.Npcs
{
    /// <summary>
    /// The NPC viewer's two panels, built in code: on the left the search, the kinds and
    /// the list of classes; on the right what the chosen one is, its profiles, its animations and the controls.
    /// </summary>
    internal sealed class NpcViewerPanel
    {
        private const float LEFT_WIDTH = 470f;
        private const float RIGHT_WIDTH = 470f;
        private const int PADDING = 14;
        private const float SPACING = 8f;
        private const float BUTTON_HEIGHT = 30f;
        private const float CHARACTER_ROW_HEIGHT = 46f;
        private const float ANIMATION_ROW_HEIGHT = 30f;
        private const int CANVAS_ORDER = 10;

        private static readonly Color PANEL_COLOR = new Color(0.04f, 0.04f, 0.06f, 0.88f);
        private static readonly Color FIELD_COLOR = new Color(0.1f, 0.11f, 0.15f);
        private static readonly Color ON_COLOR = new Color(0.27f, 0.42f, 0.7f);

        private readonly Font font;
        private readonly Transform profileGrid;
        private readonly List<GameObject> profileButtons = new List<GameObject>();
        private readonly GameObject profileSection;

        public NpcViewerPanel(Transform parent, Action<int> characterPicked, Action<int> animationPicked)
        {
            font = UiKit.LoadFont();
            UiKit.EnsureEventSystem(parent);
            Canvas canvas = UiKit.CreateCanvas("NPC viewer panel", parent, CANVAS_ORDER, true);

            Transform left = CreateSide(canvas.transform, "Classes", isLeft: true, LEFT_WIDTH);
            Title = CreateLine(left, "NPC viewer", 30, Color.white, FontStyle.Bold, 36f);
            Status = CreateLine(left, string.Empty, 17, UiKit.SECONDARY_TEXT_COLOR, FontStyle.Normal, 22f);
            Search = CreateSearchField(left);
            KindRow = CreateRow(left, "Kinds");
            Characters = new VirtualList(left, font, CHARACTER_ROW_HEIGHT, 19, 15, characterPicked);
            CreateLine(left, "Up/Down: next class   Ctrl+F or /: search   Esc: clear the search", 14,
                UiKit.SECONDARY_TEXT_COLOR, FontStyle.Normal, 18f);

            Transform right = CreateSide(canvas.transform, "Chosen", isLeft: false, RIGHT_WIDTH);
            Info = CreateLine(right, "Pick a class on the left.", 16, UiKit.TEXT_COLOR, FontStyle.Normal, 150f);
            Info.alignment = TextAnchor.UpperLeft;
            Info.horizontalOverflow = HorizontalWrapMode.Wrap;
            Info.verticalOverflow = VerticalWrapMode.Truncate;

            profileSection = UiKit.CreateRect("Profiles", right).gameObject;
            var profileLayout = profileSection.AddComponent<VerticalLayoutGroup>();
            profileLayout.spacing = 4f;
            profileLayout.childControlWidth = true;
            profileLayout.childControlHeight = true;
            profileLayout.childForceExpandHeight = false;
            CreateLine(profileSection.transform, "Profiles (skins)", 16, UiKit.SECONDARY_TEXT_COLOR,
                FontStyle.Bold, 20f);
            profileGrid = CreateGrid(profileSection.transform, new Vector2(104f, 28f));
            profileSection.SetActive(false);

            CreateLine(right, "Animations", 16, UiKit.SECONDARY_TEXT_COLOR, FontStyle.Bold, 20f);
            Animations = new VirtualList(right, font, ANIMATION_ROW_HEIGHT, 17, 0, animationPicked);
            Frame = CreateLine(right, string.Empty, 16, UiKit.TEXT_COLOR, FontStyle.Normal, 22f);
            PlayRow = CreateRow(right, "Play");
            ModeRow = CreateRow(right, "Modes");
            SpeedRow = CreateRow(right, "Speed");
            ViewRow = CreateRow(right, "View");
            CreateLine(right, "Drag: turn   Middle or Shift drag: move   Wheel: nearer   Space: pause   , . : frame",
                14, UiKit.SECONDARY_TEXT_COLOR, FontStyle.Normal, 18f);
        }

        public Text Title { get; }
        public Text Status { get; }
        public InputField Search { get; }
        public Transform KindRow { get; }
        public VirtualList Characters { get; }
        public Text Info { get; }
        public VirtualList Animations { get; }
        public Text Frame { get; }
        public Transform PlayRow { get; }
        public Transform ModeRow { get; }
        public Transform SpeedRow { get; }
        public Transform ViewRow { get; }

        /// <summary>Whether the search field takes the keys now.</summary>
        public bool IsTyping => Search.isFocused;

        /// <summary>Whether the pointer is over either panel.</summary>
        public static bool IsPointerOver =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>A button in a row of the panel; its label can be changed later.</summary>
        public Button AddButton(Transform row, string label, Action clicked, float width = 0f)
        {
            RectTransform rect = UiKit.CreateRect(label, row);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = BUTTON_HEIGHT;
            if (width > 0f)
            {
                layout.preferredWidth = width;
                layout.flexibleWidth = 0f;
            }
            else
            {
                layout.flexibleWidth = 1f;
            }

            Image background = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            UiKit.ApplyButtonColors(button, background);
            Text text = UiKit.CreateText("Label", rect, font, 16, UiKit.TEXT_COLOR, TextAnchor.MiddleCenter);
            UiKit.Stretch(text.rectTransform);
            text.text = label;
            button.onClick.AddListener(() => clicked());
            return button;
        }

        /// <summary>Draws a button as switched on or off.</summary>
        public static void ShowOn(Button button, bool isOn)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = isOn ? ON_COLOR : UiKit.BUTTON_NORMAL_COLOR;
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
        }

        public static void SetLabel(Button button, string label) =>
            button.GetComponentInChildren<Text>().text = label;

        /// <summary>Replaces the profile buttons; none hides the section.</summary>
        public void SetProfiles(IReadOnlyList<string> names, string chosen, Action<string> picked)
        {
            foreach (GameObject old in profileButtons)
            {
                UnityEngine.Object.Destroy(old);
            }

            profileButtons.Clear();
            profileSection.SetActive(names.Count > 1);
            foreach (string name in names)
            {
                Button button = AddButton(profileGrid, name, () => picked(name));
                ShowOn(button, name == chosen);
                profileButtons.Add(button.gameObject);
            }
        }

        // A panel down one side of the screen, its parts one under the other.
        private Transform CreateSide(Transform canvas, string name, bool isLeft, float width)
        {
            Image background = UiKit.CreateImage(name, canvas, PANEL_COLOR, true);
            RectTransform rect = background.rectTransform;
            rect.anchorMin = new Vector2(isLeft ? 0f : 1f, 0f);
            rect.anchorMax = new Vector2(isLeft ? 0f : 1f, 1f);
            rect.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = Vector2.zero;

            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(PADDING, PADDING, PADDING, PADDING);
            layout.spacing = SPACING;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        private Text CreateLine(Transform parent, string content, int size, Color color, FontStyle style, float height)
        {
            Text text = UiKit.CreateText("Line", parent, font, size, color, TextAnchor.MiddleLeft, style);
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var layout = text.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            return text;
        }

        private static Transform CreateRow(Transform parent, string name)
        {
            RectTransform rect = UiKit.CreateRect(name, parent);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = BUTTON_HEIGHT;
            return rect;
        }

        // Buttons of one size in as many rows as they need.
        private static Transform CreateGrid(Transform parent, Vector2 cell)
        {
            RectTransform rect = UiKit.CreateRect("Grid", parent);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = new Vector2(6f, 6f);
            rect.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rect;
        }

        private InputField CreateSearchField(Transform parent)
        {
            RectTransform rect = UiKit.CreateRect("Search", parent);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            Image background = rect.gameObject.AddComponent<Image>();
            background.color = FIELD_COLOR;

            Text text = UiKit.CreateText("Text", rect, font, 19, UiKit.TEXT_COLOR);
            Inset(text.rectTransform);
            Text placeholder = UiKit.CreateText("Placeholder", rect, font, 19, UiKit.SECONDARY_TEXT_COLOR,
                TextAnchor.MiddleLeft, FontStyle.Italic);
            Inset(placeholder.rectTransform);
            placeholder.text = "Search: name, model, type, description";

            InputField field = rect.gameObject.AddComponent<InputField>();
            field.targetGraphic = background;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            Navigation navigation = field.navigation;
            navigation.mode = Navigation.Mode.None;
            field.navigation = navigation;
            return field;
        }

        private static void Inset(RectTransform rect)
        {
            UiKit.Stretch(rect);
            rect.offsetMin = new Vector2(10f, 2f);
            rect.offsetMax = new Vector2(-10f, -2f);
        }
    }
}
