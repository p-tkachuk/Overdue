using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Inspection
{
    /// <summary>The small note in the lower left corner: the panel's key, and how many things are marked.</summary>
    internal sealed class InspectionHintView
    {
        private const int FONT_SIZE = 16;
        private const float WIDTH = 448f;
        private const float LINE_HEIGHT = 22f;
        private const float PADDING = 8f;

        /// <summary>The height the note can take, to be kept free of the panel.</summary>
        public const float MAX_HEIGHT = 2f * LINE_HEIGHT + PADDING;

        private static readonly Color BACKGROUND = new Color(0.04f, 0.04f, 0.06f, 0.7f);

        private readonly RectTransform area;
        private readonly Text text;
        private string shownKey;
        private string shownMarked;

        private InspectionHintView(Transform parent)
        {
            area = UiKit.CreateImage("InspectionHint", parent, BACKGROUND, false).rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.zero;
            area.pivot = Vector2.zero;
            area.anchoredPosition = new Vector2(InspectionPanelView.MARGIN, InspectionPanelView.MARGIN);

            text = UiKit.CreateText(
                "Text", area, UiKit.LoadFont(), FONT_SIZE, UiKit.SECONDARY_TEXT_COLOR);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(PADDING, 0f);
        }

        public static InspectionHintView Create(Transform parent) => new InspectionHintView(parent);

        /// <param name="marked">What to say about the highlighted things; empty for nothing.</param>
        public void Show(string key, string marked)
        {
            if (key == shownKey && marked == shownMarked)
            {
                return;
            }

            shownKey = key;
            shownMarked = marked;
            bool hasSecondLine = !string.IsNullOrEmpty(marked);
            text.text = hasSecondLine ? key + "\n" + marked : key;
            float lines = hasSecondLine ? 2f : 1f;
            area.sizeDelta = new Vector2(WIDTH, lines * LINE_HEIGHT + PADDING);
        }
    }
}
