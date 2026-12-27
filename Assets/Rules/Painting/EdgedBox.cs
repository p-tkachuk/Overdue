using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>The colours of a box with an edge, as controls have it, and how thick the edge is.</summary>
    internal readonly struct EdgedBox
    {
        private readonly Vector4 edge;
        private readonly Vector4 inside;
        private readonly int thickness;

        public EdgedBox(in Vector4 edge, in Vector4 inside, int thickness = 1)
        {
            this.edge = edge;
            this.inside = inside;
            this.thickness = thickness;
        }

        /// <summary>Paints it at a place. What has no size is left out.</summary>
        public void Paint(List<Cutout> to, int x, int y, int width, int height)
        {
            int right = x + width;
            int end = y + height;
            Add(to, x + thickness, y, right - thickness, y + thickness, edge);
            Add(to, x + thickness, end - thickness, right - thickness, end, edge);
            Add(to, x, y + 1, x + thickness, end - 1, edge);
            Add(to, right - thickness, y + 1, right, end - 1, edge);
            Add(to, x + thickness, y + thickness, right - thickness, end - thickness, inside);
        }

        private static void Add(List<Cutout> to, int left, int top, int right, int end, in Vector4 color)
        {
            if (left < right && top < end)
            {
                to.Add(new Cutout(new Vector2(left, top), new Vector2(right, end), color));
            }
        }
    }
}
