using System;
using System.Collections.Generic;
using Overdue.Tools.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The screen space markers by which highlighted items are found from anywhere: a dot of the group's colour
    /// where the item is, whatever is in front of it, a label where there is room for one, and at the screen's
    /// edge arrows towards those out of view. Each frame: <see cref="Project"/>, then <see cref="Draw"/>.
    /// </summary>
    internal sealed class MarkerOverlayView
    {
        /// <summary>With more in view, only the nearest are marked; one mesh cannot hold many more.</summary>
        public const int MAX_DOTS = 3000;

        // Rim places closer than the bucket size share an arrow, which also bounds how many there are.
        public const int MAX_ARROWS = 200;
        public const int MAX_LABELS = 40;
        private const float ARROW_SPACING = 44f;
        private const float ARROW_RADIUS = 9f;
        private const float ARROW_INSET = 14f;
        private const float DOT_RADIUS = 5f;
        private const float HOVERED_DOT_RADIUS = 8f;
        private const float LABEL_HEIGHT = 20f;
        private const float LABEL_GAP = 9f;
        private const int LABEL_FONT_SIZE = 16;
        private const int MAX_LABEL_TITLE = 28;

        // An estimate for the built-in font at the labels' size; measuring every candidate would cost too much.
        private const float CHARACTER_WIDTH = 8.4f;
        private const int DISTANCE_CHARACTERS = 6;

        private static readonly Comparison<MarkerPoint> NEAREST_FIRST =
            (first, second) => first.Distance.CompareTo(second.Distance);
        private static readonly Color LABEL_OUTLINE_COLOR = new Color(0f, 0f, 0f, 0.9f);

        private readonly MarkerGraphic graphic;
        private readonly RectTransform labelRoot;
        private readonly Font font;
        private readonly List<Text> labels = new List<Text>();
        private readonly LabelPlacer placer = new LabelPlacer(MAX_LABELS, LABEL_HEIGHT, LABEL_GAP);
        private readonly List<SceneItem> items = new List<SceneItem>();
        private readonly List<Vector3> centers = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<MarkerPoint> inView = new List<MarkerPoint>();
        private readonly List<int> outOfView = new List<int>();
        private readonly List<Vector3> cameraLocals = new List<Vector3>();
        private readonly List<MarkerShape> shapes = new List<MarkerShape>();
        private readonly HashSet<int> arrowPlaces = new HashSet<int>();
        private int usedLabels;

        private MarkerOverlayView(Transform parent)
        {
            font = UiKit.LoadFont();
            RectTransform graphicRect = UiKit.CreateRect("Markers", parent);
            PlaceAtLowerLeft(graphicRect);
            graphic = graphicRect.gameObject.AddComponent<MarkerGraphic>();
            graphic.raycastTarget = false;
            labelRoot = UiKit.CreateRect("Labels", parent);
            PlaceAtLowerLeft(labelRoot);
        }

        public int InViewCount => inView.Count;

        public int OutOfViewCount => outOfView.Count;

        public static MarkerOverlayView Create(Transform parent) => new MarkerOverlayView(parent);

        /// <summary>The items to mark from now on.</summary>
        public void SetItems(IReadOnlyList<SceneItem> highlighted)
        {
            items.Clear();
            colors.Clear();
            foreach (SceneItem item in highlighted)
            {
                items.Add(item);
                colors.Add(InspectionColors.Of(item.Category));
            }
        }

        /// <summary>Works out where the items are now, and where they fall in the camera's picture.</summary>
        /// <param name="middleOf">Where the middle of an item is.</param>
        public void Project(Camera camera, Func<SceneItem, Vector3> middleOf)
        {
            centers.Clear();
            inView.Clear();
            outOfView.Clear();
            cameraLocals.Clear();
            if (items.Count == 0)
            {
                return;
            }

            Rect view = camera.pixelRect;
            Vector3 eye = camera.transform.position;
            for (int index = 0; index < items.Count; index++)
            {
                centers.Add(middleOf(items[index]));
                Vector3 screenPoint = camera.WorldToScreenPoint(centers[index]);
                if (ScreenLayout.IsInView(screenPoint, camera.nearClipPlane, view))
                {
                    inView.Add(new MarkerPoint(
                        index, new Vector2(screenPoint.x, screenPoint.y), Vector3.Distance(eye, centers[index])));
                }
                else
                {
                    outOfView.Add(index);
                    cameraLocals.Add(camera.transform.InverseTransformPoint(centers[index]));
                }
            }

            inView.Sort(NEAREST_FIRST);
        }

        /// <summary>The item whose drawn marker is under the pointer, or null.</summary>
        /// <param name="pointer">In screen pixels.</param>
        /// <param name="radius">In screen pixels.</param>
        public SceneItem FindUnder(Vector2 pointer, float radius)
        {
            int found = ScreenLayout.FindUnder(inView, pointer, radius, MAX_DOTS);
            return found >= 0 ? items[inView[found].Index] : null;
        }

        /// <param name="screen">The picture in screen pixels.</param>
        /// <param name="scale">Screen pixels per canvas unit.</param>
        /// <param name="covered">The part of the screen the panel covers, in canvas units; empty for none.</param>
        /// <param name="hovered">The item pointed at; its dot is larger, and the tooltip names it.</param>
        public void Draw(Rect screen, float scale, Rect covered, SceneItem hovered)
        {
            shapes.Clear();
            var view = new Rect(screen.position / scale, screen.size / scale);
            AddArrows(view, covered);
            int dotCount = Mathf.Min(inView.Count, MAX_DOTS);
            int hoveredPoint = -1;
            // The farthest first, so that nearer dots lie over farther ones.
            for (int index = dotCount - 1; index >= 0; index--)
            {
                MarkerPoint point = inView[index];
                if (ReferenceEquals(items[point.Index], hovered))
                {
                    hoveredPoint = index;
                    continue;
                }

                shapes.Add(new MarkerShape(point.Position / scale, DOT_RADIUS, colors[point.Index]));
            }

            if (hoveredPoint >= 0)
            {
                MarkerPoint point = inView[hoveredPoint];
                shapes.Add(new MarkerShape(point.Position / scale, HOVERED_DOT_RADIUS, colors[point.Index]));
            }

            graphic.Show(shapes);
            DrawLabels(view, scale, covered, dotCount, hovered);
        }

        private void AddArrows(Rect view, Rect covered)
        {
            arrowPlaces.Clear();
            for (int index = 0; index < outOfView.Count && arrowPlaces.Count < MAX_ARROWS; index++)
            {
                // The direction comes from the camera's space: with square pixels it is the same on the screen.
                Vector2 place = ScreenLayout.EdgePoint(cameraLocals[index], view, ARROW_INSET);
                if (!arrowPlaces.Add(ScreenLayout.EdgeBucket(place, ARROW_SPACING)))
                {
                    continue;
                }

                Vector2 direction = (place - view.center).normalized;
                // Beside the panel rather than hidden under it.
                if (covered.Contains(place))
                {
                    place.x = covered.xMax + ARROW_INSET;
                }

                shapes.Add(new MarkerShape(place, ARROW_RADIUS, colors[outOfView[index]], direction));
            }
        }

        // The nearest are labelled first. Where the name has no room, the distance alone may.
        private void DrawLabels(Rect view, float scale, Rect covered, int dotCount, SceneItem hovered)
        {
            usedLabels = 0;
            placer.Reset(view);
            if (covered.width > 0f && covered.height > 0f)
            {
                placer.Block(covered);
            }

            for (int index = 0; index < dotCount && !placer.IsFull; index++)
            {
                MarkerPoint point = inView[index];
                SceneItem item = items[point.Index];
                Vector2 marker = point.Position / scale;
                if (ReferenceEquals(item, hovered) || covered.Contains(marker))
                {
                    continue;
                }

                int titleLength = Mathf.Min(item.Title?.Length ?? 0, MAX_LABEL_TITLE);
                if (placer.TryPlace(marker, (titleLength + DISTANCE_CHARACTERS) * CHARACTER_WIDTH, out Rect place))
                {
                    string title = TooltipContent.OneLine(item.Title, MAX_LABEL_TITLE);
                    ShowLabel($"{title} {ScreenLayout.DistanceText(point.Distance)}", place, marker);
                }
                else if (placer.TryPlace(marker, DISTANCE_CHARACTERS * CHARACTER_WIDTH, out place))
                {
                    ShowLabel(ScreenLayout.DistanceText(point.Distance), place, marker);
                }
            }

            for (int index = usedLabels; index < labels.Count; index++)
            {
                if (labels[index].gameObject.activeSelf)
                {
                    labels[index].gameObject.SetActive(false);
                }
            }
        }

        private void ShowLabel(string content, Rect place, Vector2 marker)
        {
            if (usedLabels == labels.Count)
            {
                labels.Add(CreateLabel());
            }

            Text label = labels[usedLabels++];
            label.gameObject.SetActive(true);
            label.text = content;
            // Left of the marker, the text ends beside it.
            label.alignment = place.xMin >= marker.x ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            RectTransform rect = label.rectTransform;
            rect.anchoredPosition = place.position;
            rect.sizeDelta = place.size;
        }

        private Text CreateLabel()
        {
            Text label = UiKit.CreateText(
                "Label", labelRoot, font, LABEL_FONT_SIZE, UiKit.TEXT_COLOR);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            PlaceAtLowerLeft(label.rectTransform);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = LABEL_OUTLINE_COLOR;
            return label;
        }

        private static void PlaceAtLowerLeft(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }
    }
}
