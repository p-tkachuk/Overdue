using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Tools.Interface;
using UnityEngine;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// What the inspector shows over the picture: the panel, the box by the pointer, the marks of what is highlighted,
    /// and a note in the corner.
    /// </summary>
    internal sealed class InspectionOverlays
    {
        private const string OPEN_HINT = "Tab: inspection panel";
        private const string CLOSE_HINT = "Tab: hide the inspection panel";

        // How close to a mark's middle the pointer must be, in units of the canvas.
        private const float MARKER_REACH = 10f;

        // Marks lie under the panel, the box over both.
        private const int MARKER_ORDER = 1;
        private const int PANEL_ORDER = 2;
        private const int TOOLTIP_ORDER = 3;

        private readonly InspectionSettings settings;
        private readonly GameObject owner;
        private readonly Canvas panelCanvas;
        private readonly MarkerOverlayView markers;
        private readonly InspectionPanelView panel;
        private readonly InspectionHintView hint;
        private readonly HoverTooltipView tooltip;

        private string marked = string.Empty;
        private (int All, int InView, int OutOfView) markedCounts;
        private int highlighted;

        public InspectionOverlays(Transform parent, InspectionSettings settings)
        {
            this.settings = settings;
            UiKit.EnsureEventSystem(parent);
            owner = new GameObject("InspectionOverlays");
            owner.transform.SetParent(parent, false);

            // The marks have a canvas of their own: they move with the camera, the panel rarely changes.
            Canvas markerCanvas = UiKit.CreateCanvas("Markers", owner.transform, MARKER_ORDER, false);
            panelCanvas = UiKit.CreateCanvas("Panel", owner.transform, PANEL_ORDER, true);
            Canvas tooltipCanvas = UiKit.CreateCanvas("Tooltip", owner.transform, TOOLTIP_ORDER, false);
            markers = MarkerOverlayView.Create(markerCanvas.transform);
            panel = new InspectionPanelView(panelCanvas.transform, settings) { IsOpen = false };
            hint = InspectionHintView.Create(panelCanvas.transform);
            tooltip = HoverTooltipView.Create(tooltipCanvas.transform);
            IsShown = false;
        }

        public bool IsShown
        {
            get => owner.activeSelf;
            set => owner.SetActive(value);
        }

        public void SwitchPanel() => panel.IsOpen = !panel.IsOpen;

        public bool IsOverPanel(Vector2 pointer) => IsShown && panel.Contains(pointer);

        /// <summary>Shows the settings and the things as they are now.</summary>
        public void Refresh(string mapName, IReadOnlyList<SceneItem> items)
        {
            panel.Refresh(mapName, items);
            List<SceneItem> wanted = items.Where(settings.IsHighlighted).ToList();
            highlighted = wanted.Count;
            markers.SetItems(wanted);
        }

        /// <summary>Finds where the marks are in this frame.</summary>
        public void Project(Camera camera, Func<SceneItem, Vector3> middleOf)
        {
            panel.FitHeight(Screen().y - 3f * InspectionPanelView.MARGIN - InspectionHintView.MAX_HEIGHT);
            markers.Project(camera, middleOf);
        }

        /// <summary>The highlighted item whose mark is under the pointer; null for none.</summary>
        /// <param name="pointer">In pixels of the screen.</param>
        public SceneItem MarkedUnder(Vector2 pointer) => markers.FindUnder(pointer, MARKER_REACH * Scale());

        /// <param name="hovered">The one pointed at; null for none.</param>
        /// <param name="pointer">In pixels of the screen.</param>
        public void Draw(Camera camera, SceneItem hovered, Vector2 pointer)
        {
            float scale = Scale();
            Vector2 screen = Screen();
            Rect covered = panel.IsOpen
                ? new Rect(
                    InspectionPanelView.MARGIN, screen.y - InspectionPanelView.MARGIN - panel.Height,
                    InspectionPanelView.WIDTH, panel.Height)
                : Rect.zero;
            markers.Draw(camera.pixelRect, scale, covered, hovered);
            if (hovered == null)
            {
                tooltip.Hide();
            }
            else
            {
                tooltip.Show(hovered, InspectionColors.Of(hovered.Category), pointer / scale, screen);
            }

            // The words are made anew only when a number in them changes.
            var counts = (highlighted, markers.InViewCount, markers.OutOfViewCount);
            if (counts != markedCounts)
            {
                markedCounts = counts;
                marked = WordsOf(counts.highlighted, counts.InViewCount, counts.OutOfViewCount);
            }

            hint.Show(panel.IsOpen ? CLOSE_HINT : OPEN_HINT, marked);
        }

        private float Scale() => Mathf.Max(panelCanvas.scaleFactor, 0.01f);

        private Vector2 Screen() => ((RectTransform)panelCanvas.transform).rect.size;

        private static string WordsOf(int all, int inView, int outOfView) => all == 0 ? string.Empty
            : inView > MarkerOverlayView.MAX_DOTS
                ? $"Highlighted: {inView} in view, nearest {MarkerOverlayView.MAX_DOTS} marked"
                : $"Highlighted: {inView} in view, {outOfView} out of view";
    }
}
