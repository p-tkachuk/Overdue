using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// The list of maps, built in code: a full-screen panel with a title, a status line and a scrollable grid holding
    /// one button per map.
    /// </summary>
    public sealed class MapMenuView
    {
        private const string TITLE = "Anachronox maps";
        private const int PANEL_PADDING = 60;
        private const int CANVAS_ORDER = 0;
        // Above every other canvas of the tools.
        private const int COVERING_ORDER = 1000;
        private const float SECTION_SPACING = 16f;
        private const float SCROLL_SENSITIVITY = 30f;

        // At the canvas's 1920 by 1080 this gives six columns, so about 100 maps fit without scrolling.
        private static readonly Vector2 BUTTON_SIZE = new Vector2(280f, 38f);
        private static readonly Vector2 BUTTON_SPACING = new Vector2(10f, 10f);

        private static readonly Color BACKGROUND_COLOR = new Color(0.04f, 0.04f, 0.06f, 0.92f);

        private readonly Font font;
        private readonly GameObject root;
        private readonly Text status;

        private MapMenuView(Transform parent, IReadOnlyList<string> mapNames, Action<string> onMapChosen)
        {
            font = UiKit.LoadFont();
            UiKit.EnsureEventSystem(parent);
            Canvas canvas = UiKit.CreateCanvas("MapMenuCanvas", parent, CANVAS_ORDER, true);
            root = canvas.gameObject;
            Transform panel = CreatePanel(root.transform);
            UiKit.CreateText("Title", panel, font, 40, Color.white, fontStyle: FontStyle.Bold).text = TITLE;
            status = UiKit.CreateText("Status", panel, font, 22, UiKit.SECONDARY_TEXT_COLOR);
            Transform grid = CreateScrollingGrid(panel);
            foreach (string mapName in mapNames)
            {
                CreateMapButton(grid, mapName, onMapChosen);
            }
        }

        public bool IsOpen
        {
            get => root.activeSelf;
            set => root.SetActive(value);
        }

        /// <summary>Builds the menu under <paramref name="parent"/>, with buttons in the given order.</summary>
        public static MapMenuView Create(Transform parent, IReadOnlyList<string> mapNames, Action<string> onMapChosen) =>
            new MapMenuView(parent, mapNames, onMapChosen);

        public void SetStatus(string text) => status.text = text;

        /// <summary>Takes the menu away for good.</summary>
        public void Discard() => UnityEngine.Object.Destroy(root);

        /// <summary>Draws this menu over the others and keeps clicks from reaching what it covers.</summary>
        public void CoverOthers()
        {
            root.GetComponent<Canvas>().sortingOrder = COVERING_ORDER;
            root.GetComponentInChildren<Image>(true).raycastTarget = true;
        }

        private static Transform CreatePanel(Transform parent)
        {
            Image background = UiKit.CreateImage("Panel", parent, BACKGROUND_COLOR, false);
            UiKit.Stretch(background.rectTransform);

            var layout = background.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(PANEL_PADDING, PANEL_PADDING, PANEL_PADDING, PANEL_PADDING);
            layout.spacing = SECTION_SPACING;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return background.transform;
        }

        // ScrollRect > Viewport (Mask) > Content (grid sized to its buttons by a ContentSizeFitter).
        private static Transform CreateScrollingGrid(Transform parent)
        {
            RectTransform scrollView = UiKit.CreateRect("MapList", parent);
            scrollView.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Takes clicks, so the mouse wheel also scrolls over the gaps between buttons.
            RectTransform viewport = UiKit.CreateImage("Viewport", scrollView, Color.white, true).rectTransform;
            UiKit.Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            RectTransform content = UiKit.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = BUTTON_SIZE;
            grid.spacing = BUTTON_SPACING;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollView.gameObject.AddComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = SCROLL_SENSITIVITY;
            return content;
        }

        private void CreateMapButton(Transform grid, string mapName, Action<string> onMapChosen)
        {
            Image image = UiKit.CreateImage(mapName, grid, Color.white, true);
            var button = image.gameObject.AddComponent<Button>();
            UiKit.ApplyButtonColors(button, image);
            button.onClick.AddListener(() => onMapChosen(mapName));

            Text label = UiKit.CreateText("Label", image.transform, font, 22, UiKit.TEXT_COLOR, TextAnchor.MiddleCenter);
            label.text = mapName;
            UiKit.Stretch(label.rectTransform);
        }
    }
}
