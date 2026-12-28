using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Draws one group over the level. What the game does not draw is shown while the group is: zones and walls as wire
    /// edges with a faint filling, points as small markers, and who is not there as a tint with a box. These are behind
    /// what is in front of them. What is highlighted is drawn over everything, through walls: with a see-through
    /// filling, a rim and its edges. The meshes are made anew only when something in them has changed.
    /// </summary>
    internal sealed class CategoryDrawing
    {
        // What is only shown comes after what the level draws and is hidden by what is in front. All fillings of
        // highlights come before all rims, so that no rim crosses a filling.
        private const int GHOST_QUEUE = 3140;
        private const int SHOWN_FILL_QUEUE = 3150;
        private const int SHOWN_LINE_QUEUE = 3160;
        private const int FILL_QUEUE = 4000;
        private const int VOLUME_FILL_QUEUE = 4005;
        private const int RIM_QUEUE = 4010;
        private const int LINE_QUEUE = 4020;

        // Each of these tints a pixel once.
        private const int SOLID_STENCIL = 1;
        private const int VOLUME_STENCIL = 4;

        private const float FILL_ALPHA = 0.35f;
        private const float VOLUME_FILL_ALPHA = 0.12f;
        private const float SHOWN_VOLUME_ALPHA = 0.07f;
        private const float SHOWN_MARKER_ALPHA = 0.6f;
        private const float GHOST_ALPHA = 0.45f;

        // How much nearer than they are things count that lie on what the level draws.
        private const float SURFACE_PULL = 0.002f;

        private readonly SceneCategory category;
        private readonly OverlayGroup group;
        private readonly Gathered gathered;
        private readonly List<ItemShape> shapes = new List<ItemShape>();
        private readonly List<ItemShape> highlighted = new List<ItemShape>();

        // Null until the group is first shown, or something of it is first highlighted.
        private ShownParts shown;
        private HighlightParts highlight;
        private bool isShownStale = true;
        private bool isHighlightStale = true;

        public CategoryDrawing(SceneCategory category, OverlayGroup group, Gathered gathered)
        {
            this.category = category;
            this.group = group;
            this.gathered = gathered;
        }

        /// <summary>Has these from now on.</summary>
        public void Take(IEnumerable<ItemShape> all)
        {
            shapes.Clear();
            shapes.AddRange(all);
            isShownStale = true;
        }

        /// <summary>One of its shapes looks otherwise now.</summary>
        public void Mark(ItemShape shape)
        {
            isShownStale = true;
            isHighlightStale |= shape.IsHighlighted;
        }

        /// <summary>Has been told what is highlighted now.</summary>
        public void Choose()
        {
            if (!highlighted.SequenceEqual(shapes.Where(shape => shape.IsHighlighted)))
            {
                highlighted.Clear();
                highlighted.AddRange(shapes.Where(shape => shape.IsHighlighted));
                isHighlightStale = true;
            }
        }

        /// <summary>Makes the meshes as they have to be now.</summary>
        /// <param name="isShown">Whether the group is.</param>
        public void Draw(bool isShown)
        {
            if (!InspectionSettings.IsDrawnByGame(category))
            {
                DrawShown(isShown);
            }

            if (isHighlightStale)
            {
                isHighlightStale = false;
                DrawHighlight();
            }
        }

        private void DrawShown(bool isShown)
        {
            if (isShown && isShownStale)
            {
                isShownStale = false;
                gathered.Clear();
                foreach (ItemShape shape in shapes)
                {
                    shape.AddTriangles(shape is PointShape ? gathered.Markers
                        : shape.Target.IsVolume ? gathered.Volumes : gathered.Solids);
                    gathered.AddEdges(shape.Edges);
                }

                shown ??= new ShownParts(category, group);
                shown.Show(gathered);
            }

            shown?.SetWanted(isShown);
        }

        private void DrawHighlight()
        {
            if (highlighted.Count == 0 && highlight == null)
            {
                return;
            }

            gathered.Clear();
            foreach (ItemShape shape in highlighted)
            {
                shape.AddTriangles(shape.Target.IsVolume ? gathered.Volumes : gathered.Solids);
                gathered.AddEdges(shape.Edges);
            }

            highlight ??= new HighlightParts(category, group);
            highlight.Show(gathered);
        }

        private sealed class ShownParts
        {
            private readonly OverlayPart ghosts;
            private readonly OverlayPart volumes;
            private readonly OverlayPart markers;
            private readonly OverlayPart edges;

            public ShownParts(SceneCategory category, OverlayGroup group)
            {
                Color color = InspectionColors.Of(category);
                InspectionMaterials materials = group.Materials;
                ghosts = group.Add($"{category} tint", materials.Fill(
                    color, GHOST_ALPHA, CompareFunction.LessEqual, GHOST_QUEUE, pull: SURFACE_PULL));
                volumes = group.Add($"{category} filling", materials.Fill(
                    color, SHOWN_VOLUME_ALPHA, CompareFunction.LessEqual, SHOWN_FILL_QUEUE));
                markers = group.Add($"{category} markers", materials.Fill(
                    color, SHOWN_MARKER_ALPHA, CompareFunction.LessEqual, SHOWN_FILL_QUEUE));
                edges = group.Add($"{category} edges", materials.Lines(
                    color, 1.25f, 0.75f, CompareFunction.LessEqual, SHOWN_LINE_QUEUE, SURFACE_PULL));
            }

            public void Show(Gathered all)
            {
                ghosts.Show(all.Solids);
                volumes.Show(all.Volumes);
                markers.Show(all.Markers);
                edges.ShowLines(all.Edges);
            }

            public void SetWanted(bool isWanted) =>
                ghosts.IsWanted = volumes.IsWanted = markers.IsWanted = edges.IsWanted = isWanted;
        }

        private sealed class HighlightParts
        {
            private readonly OverlayPart solids;
            private readonly OverlayPart volumes;
            private readonly OverlayPart edges;

            public HighlightParts(SceneCategory category, OverlayGroup group)
            {
                Color color = InspectionColors.Of(category);
                InspectionMaterials materials = group.Materials;
                solids = group.Add(
                    $"{category} highlight",
                    materials.Fill(color, FILL_ALPHA, CompareFunction.Always, FILL_QUEUE, SOLID_STENCIL),
                    materials.Fill(color, 1f, CompareFunction.Always, RIM_QUEUE, SOLID_STENCIL, expandPixels: 2f));
                volumes = group.Add($"{category} highlighted volumes", materials.Fill(
                    color, VOLUME_FILL_ALPHA, CompareFunction.Always, VOLUME_FILL_QUEUE, VOLUME_STENCIL));
                edges = group.Add(
                    $"{category} highlight edges",
                    materials.Lines(color, 2f, 1.25f, CompareFunction.Always, LINE_QUEUE));
            }

            public void Show(Gathered all)
            {
                solids.Show(all.Solids);
                volumes.Show(all.Volumes);
                edges.ShowLines(all.Edges);
            }
        }
    }
}
