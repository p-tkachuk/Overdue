using System;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// What the inspector's panel is made of: a background that scrolls when it is too high for the screen, and in it
    /// lines, switches and buttons, one row below the other.
    /// </summary>
    internal sealed class PanelKit
    {
        public const float ROW_HEIGHT = 28f;
        public const int ROW_SIZE = 20;
        public const int NOTE_SIZE = 16;
        private const int BUTTON_SIZE = 18;

        private const float SCROLL_SENSITIVITY = 30f;
        private const float BOX_SIZE = 20f;
        private const float BOX_BORDER = 2f;
        private const float MARK_SIZE = 12f;

        private static readonly Color BACKGROUND = new Color(0.04f, 0.04f, 0.06f, 0.86f);
        private static readonly Color BORDER_COLOR = new Color(0.45f, 0.48f, 0.58f);

        private readonly Font font = UiKit.LoadFont();
        private readonly float padding;

        /// <param name="padding">How far everything is from the panel's left edge.</param>
        public PanelKit(string name, Transform parent, float padding)
        {
            this.padding = padding;

            // It takes clicks, so that they never reach the level, and scrolls by wheel or drag.
            Area = UiKit.CreateImage(name, parent, BACKGROUND, true).rectTransform;
            RectTransform viewport = UiKit.CreateRect("Viewport", Area);
            UiKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            Content = UiKit.CreateRect("Content", viewport);
            Content.anchorMin = new Vector2(0f, 1f);
            Content.anchorMax = Vector2.one;
            Content.pivot = new Vector2(0.5f, 1f);
            Content.anchoredPosition = Vector2.zero;

            var scrolling = Area.gameObject.AddComponent<ScrollRect>();
            scrolling.content = Content;
            scrolling.viewport = viewport;
            scrolling.horizontal = false;
            scrolling.movementType = ScrollRect.MovementType.Clamped;
            scrolling.scrollSensitivity = SCROLL_SENSITIVITY;
        }

        public RectTransform Area { get; }

        public RectTransform Content { get; }

        /// <summary>How far down the next row begins.</summary>
        public float Top { get; set; }

        public Text AddText(
            string name, string words, int size, Color color, float left, float width, float height,
            TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            Text text = UiKit.CreateText(name, Content, font, size, color, alignment, style);
            text.text = words;
            UiKit.PlaceFromTopLeft(text.rectTransform, padding + left, Top, width, height);
            return text;
        }

        public Image AddSwatch(string name, Color color, float size)
        {
            Image swatch = UiKit.CreateImage(name, Content, color, false);
            UiKit.PlaceFromTopLeft(swatch.rectTransform, padding, Top + (ROW_HEIGHT - size) * 0.5f, size, size);
            return swatch;
        }

        /// <summary>A switch: the whole cell takes the click, and the box in its middle shows how it stands.</summary>
        public Toggle AddSwitch(string name, float left, float width, bool isOn, Action<bool> changed)
        {
            Image cell = UiKit.CreateImage(name, Content, Color.clear, true);

            // Built while inactive, so that the toggle first draws itself with its mark in place.
            cell.gameObject.SetActive(false);
            UiKit.PlaceFromTopLeft(cell.rectTransform, padding + left, Top, width, ROW_HEIGHT);
            Image border = UiKit.CreateImage("Border", cell.transform, BORDER_COLOR, false);
            border.rectTransform.sizeDelta = Vector2.one * (BOX_SIZE + BOX_BORDER);
            Image box = UiKit.CreateImage("Box", border.transform, Color.white, false);
            box.rectTransform.sizeDelta = Vector2.one * BOX_SIZE;
            Image mark = UiKit.CreateImage("Mark", box.transform, UiKit.TEXT_COLOR, false);
            mark.rectTransform.sizeDelta = Vector2.one * MARK_SIZE;

            var toggle = cell.gameObject.AddComponent<Toggle>();
            UiKit.ApplyButtonColors(toggle, box);
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.graphic = mark;
            toggle.SetIsOnWithoutNotify(isOn);
            toggle.onValueChanged.AddListener(value => changed(value));
            cell.gameObject.SetActive(true);
            return toggle;
        }

        public void AddButton(string label, float left, float width, float height, Action clicked)
        {
            Image image = UiKit.CreateImage(label, Content, Color.white, true);
            UiKit.PlaceFromTopLeft(image.rectTransform, padding + left, Top, width, height);
            var button = image.gameObject.AddComponent<Button>();
            UiKit.ApplyButtonColors(button, image);
            button.onClick.AddListener(() => clicked());
            Text text = UiKit.CreateText(
                "Text", image.transform, font, BUTTON_SIZE, UiKit.TEXT_COLOR, TextAnchor.MiddleCenter);
            text.text = label;
            UiKit.Stretch(text.rectTransform);
        }
    }
}
