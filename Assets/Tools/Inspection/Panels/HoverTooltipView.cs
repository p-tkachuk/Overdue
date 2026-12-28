using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Inspection
{
    /// <summary>The box by the pointer that says what the item pointed at is.</summary>
    internal sealed class HoverTooltipView
    {
        private const float MIN_TEXT_WIDTH = 200f;
        private const float MAX_TEXT_WIDTH = 520f;
        private const float PADDING = 10f;
        private const float SPACING = 4f;

        // In seconds. What is said of an item changes while it is pointed at, but gathering it takes a while.
        private const float ASKED_AGAIN_AFTER = 0.25f;

        private static readonly Vector2 POINTER_OFFSET = new Vector2(20f, 20f);
        private static readonly Color BACKGROUND = new Color(0.04f, 0.04f, 0.06f, 0.94f);
        private static readonly Color ACTION_COLOR = new Color(1f, 0.84f, 0.4f);

        private readonly RectTransform area;
        private readonly Text title;
        private readonly Text group;
        private readonly Text details;
        private readonly Text action;
        private SceneItem shown;
        private float askedAt;

        private HoverTooltipView(Transform parent)
        {
            Font font = UiKit.LoadFont();
            area = UiKit.CreateImage("InspectionTooltip", parent, BACKGROUND, false).rectTransform;
            // Measured from the lower left corner of the screen to the tooltip's upper left corner.
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.zero;
            area.pivot = new Vector2(0f, 1f);
            title = CreateLine("Title", font, 20, Color.white, FontStyle.Bold);
            group = CreateLine("Group", font, 18, UiKit.TEXT_COLOR, FontStyle.Normal);
            details = CreateLine("Details", font, 17, UiKit.SECONDARY_TEXT_COLOR, FontStyle.Normal);
            action = CreateLine("Action", font, 18, ACTION_COLOR, FontStyle.Bold);
            area.gameObject.SetActive(false);
        }

        public static HoverTooltipView Create(Transform parent) => new HoverTooltipView(parent);

        /// <param name="pointer">In canvas units from the lower left corner.</param>
        /// <param name="screen">The size of the screen in canvas units.</param>
        public void Show(SceneItem item, Color groupColor, Vector2 pointer, Vector2 screen)
        {
            area.gameObject.SetActive(true);
            if (item != shown || Time.unscaledTime - askedAt >= ASKED_AGAIN_AFTER)
            {
                TooltipContent content = TooltipContent.Of(item);
                if (item != shown || content.Details != details.text)
                {
                    Fill(content);
                }

                shown = item;
                askedAt = Time.unscaledTime;
            }

            // The group's colour with some white in it, so that a dark one can still be read.
            Color readable = Color.Lerp(groupColor, Color.white, 0.25f);
            group.color = new Color(readable.r, readable.g, readable.b, 1f);
            area.anchoredPosition = ScreenLayout.PlaceTooltip(pointer, area.sizeDelta, screen, POINTER_OFFSET);
        }

        public void Hide()
        {
            shown = null;
            area.gameObject.SetActive(false);
        }

        private void Fill(TooltipContent content)
        {
            title.text = content.Title;
            group.text = content.Group;
            details.text = content.Details;
            action.text = content.Action;

            float width = MIN_TEXT_WIDTH;
            foreach (Text line in Lines())
            {
                width = Mathf.Max(width, line.preferredWidth);
            }

            width = Mathf.Min(Mathf.Ceil(width) + 1f, MAX_TEXT_WIDTH);
            float top = PADDING;
            foreach (Text line in Lines())
            {
                bool isUsed = line.text.Length > 0;
                line.gameObject.SetActive(isUsed);
                if (!isUsed)
                {
                    continue;
                }

                // The width comes first: the height depends on where the lines wrap.
                UiKit.PlaceFromTopLeft(line.rectTransform, PADDING, top, width, 0f);
                float height = Mathf.Ceil(line.preferredHeight);
                line.rectTransform.sizeDelta = new Vector2(width, height);
                top += height + SPACING;
            }

            area.sizeDelta = new Vector2(width + 2f * PADDING, top - SPACING + PADDING);
        }

        private Text[] Lines() => new[] { title, group, details, action };

        private Text CreateLine(
            string name, Font font, int size, Color color, FontStyle fontStyle)
        {
            Text line = UiKit.CreateText(
                name, area, font, size, color, TextAnchor.UpperLeft, fontStyle);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            return line;
        }
    }
}
