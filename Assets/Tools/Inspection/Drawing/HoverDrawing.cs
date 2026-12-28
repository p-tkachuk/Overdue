using UnityEngine.Rendering;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Tools.Inspection
{
    /// <summary>Marks what is pointed at, in white and over everything else.</summary>
    internal sealed class HoverDrawing
    {
        private const int FILL_QUEUE = 4030;
        private const int RIM_QUEUE = 4040;
        private const int LINE_QUEUE = 4050;
        private const int STENCIL = 2;
        private const float FILL_ALPHA = 0.3f;
        private const float VOLUME_FILL_ALPHA = 0.1f;

        private readonly Gathered gathered;
        private readonly OverlayPart solid;
        private readonly OverlayPart volume;
        private readonly OverlayPart edges;
        private ItemShape drawn;

        public HoverDrawing(OverlayGroup group, Gathered gathered)
        {
            this.gathered = gathered;
            InspectionMaterials materials = group.Materials;
            solid = group.Add(
                "Pointed at",
                materials.Fill(InspectionColors.HOVER, FILL_ALPHA, CompareFunction.Always, FILL_QUEUE, STENCIL),
                materials.Fill(
                    InspectionColors.HOVER, 1f, CompareFunction.Always, RIM_QUEUE, STENCIL, expandPixels: 3.5f));
            volume = group.Add("Pointed at volume", materials.Fill(
                InspectionColors.HOVER, VOLUME_FILL_ALPHA, CompareFunction.Always, FILL_QUEUE, STENCIL));
            edges = group.Add(
                "Pointed at edges",
                materials.Lines(InspectionColors.HOVER, 3f, 1.75f, CompareFunction.Always, LINE_QUEUE));
        }

        /// <param name="shape">Null for none. What cannot be pointed at now is not marked.</param>
        /// <param name="hasChanged">Whether it looks otherwise than in the last frame.</param>
        public void Draw(ItemShape shape, bool hasChanged)
        {
            ItemShape wanted = shape != null && shape.IsPickable ? shape : null;
            if (wanted == drawn && !(hasChanged && wanted != null))
            {
                return;
            }

            drawn = wanted;
            gathered.Clear();
            if (wanted != null)
            {
                wanted.AddTriangles(wanted.Target.IsVolume ? gathered.Volumes : gathered.Solids);
                gathered.AddEdges(wanted.Edges);
                if (wanted is PointShape)
                {
                    // A marker is small: a box twice its size around it tells which one is meant.
                    MapVector reach = wanted.Target.Maxs - wanted.Target.Mins;
                    gathered.AddEdges(InspectionShapes.BoxEdges(
                        InspectionShapes.BoxCorners(wanted.Middle - reach, wanted.Middle + reach)));
                }
            }

            solid.Show(gathered.Solids);
            volume.Show(gathered.Volumes);
            edges.ShowLines(gathered.Edges);
        }
    }
}
