using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Overdue.Tools.Interface
{
    /// <summary>The pieces our tools' screens are built from, with their font and the colours of the plain ones.</summary>
    internal static class UiKit
    {
        public static readonly Color BUTTON_NORMAL_COLOR = new Color(0.16f, 0.18f, 0.24f);
        public static readonly Color BUTTON_HIGHLIGHTED_COLOR = new Color(0.26f, 0.32f, 0.45f);
        public static readonly Color BUTTON_PRESSED_COLOR = new Color(0.35f, 0.45f, 0.65f);
        public static readonly Color TEXT_COLOR = new Color(0.92f, 0.92f, 0.95f);
        public static readonly Color SECONDARY_TEXT_COLOR = new Color(0.72f, 0.72f, 0.78f);

        private const string BUILT_IN_FONT = "LegacyRuntime.ttf";
        private const float BALANCED_WIDTH_HEIGHT_MATCH = 0.5f;
        private static readonly Vector2 REFERENCE_RESOLUTION = new Vector2(1920f, 1080f);

        public static Font LoadFont() => Resources.GetBuiltinResource<Font>(BUILT_IN_FONT);

        /// <summary>Makes the one event system that uGUI needs to receive clicks, unless there is one.</summary>
        public static void EnsureEventSystem(Transform parent)
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);
        }

        /// <summary>A screen space overlay canvas for a screen of 1920 by 1080, scaled to the one there is.</summary>
        /// <param name="takesClicks">Without it, the pointer passes through everything on the canvas.</param>
        public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder, bool takesClicks)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = REFERENCE_RESOLUTION;
            scaler.matchWidthOrHeight = BALANCED_WIDTH_HEIGHT_MATCH;
            if (takesClicks)
            {
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var uiObject = new GameObject(name, typeof(RectTransform));
            uiObject.transform.SetParent(parent, false);
            return (RectTransform)uiObject.transform;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Places a rect measured from its parent's upper left corner, with y counted downwards.</summary>
        public static void PlaceFromTopLeft(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static Image CreateImage(string name, Transform parent, Color color, bool takesClicks)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = takesClicks;
            return image;
        }

        public static Text CreateText(
            string name, Transform parent, Font font, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle fontStyle = FontStyle.Normal)
        {
            var text = CreateRect(name, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = fontStyle;
            text.raycastTarget = false;
            // Names come from the map's data: "<" in one must show as it is.
            text.supportRichText = false;
            // A line a little taller than its box is still drawn.
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>The tints of a plain button. The graphic they tint must be white.</summary>
        public static void ApplyButtonColors(Selectable selectable, Graphic graphic)
        {
            graphic.color = Color.white;
            selectable.targetGraphic = graphic;
            ColorBlock colors = selectable.colors;
            colors.normalColor = BUTTON_NORMAL_COLOR;
            colors.highlightedColor = BUTTON_HIGHLIGHTED_COLOR;
            colors.selectedColor = BUTTON_HIGHLIGHTED_COLOR;
            colors.pressedColor = BUTTON_PRESSED_COLOR;
            selectable.colors = colors;

            // Without navigation a click does not select the control, so that W A S D never move a selection
            // through the panel and Enter or Space never press what was clicked last.
            Navigation navigation = selectable.navigation;
            navigation.mode = Navigation.Mode.None;
            selectable.navigation = navigation;
        }
    }
}
