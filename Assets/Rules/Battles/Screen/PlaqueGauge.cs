using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// Shows how near somebody's next turn is: a square that fills like a clock, and has another colour when it is
    /// full. It is put together of eight triangles round its middle.
    /// </summary>
    internal sealed class PlaqueGauge
    {
        private const int LEFT = 6, TOP = 6, SIZE = 48;
        private const int MIDDLE = LEFT + SIZE / 2;
        private const int END = LEFT + SIZE;
        private const int TRIANGLES = 8;
        private const double ANGLE_OF_TRIANGLE = Math.PI / 4.0;

        // Where the triangles meet the rim, from straight up to the right. Every second one is a corner.
        private readonly Vector2[] rim =
        {
            new Vector2(MIDDLE, TOP), new Vector2(END, TOP), new Vector2(END, MIDDLE), new Vector2(END, END),
            new Vector2(MIDDLE, END), new Vector2(LEFT, END), new Vector2(LEFT, MIDDLE), new Vector2(LEFT, TOP),
        };

        /// <param name="x">The left side of the plaque on the screen.</param>
        /// <param name="y">Its top.</param>
        /// <param name="gauge">From 1 on it is full; below 0 it is as 0.</param>
        public void Paint(List<Cutout> to, int x, int y, float gauge)
        {
            if (gauge >= 1f)
            {
                PlaqueBox.Add(to, x + LEFT, y + TOP, SIZE, SIZE, PlaqueColor.GREEN);
                return;
            }

            float filled = Math.Max(gauge, 0f) * TRIANGLES;
            int full = (int)filled;
            var corner = new Vector2(x, y);
            for (int at = 0; at < full; at++)
            {
                AddTriangle(to, corner, rim[at], rim[(at + 1) % TRIANGLES]);
            }

            float rest = filled - full;
            if (rest > 0f)
            {
                AddTriangle(to, corner, rim[full], Reached(full, rest));
            }
        }

        private static void AddTriangle(List<Cutout> to, Vector2 corner, Vector2 from, Vector2 until)
        {
            var middle = new CutoutCorner(corner + new Vector2(MIDDLE, MIDDLE), PlaqueColor.RED);
            var last = new CutoutCorner(corner + until, PlaqueColor.RED);
            to.Add(new Cutout(
                null, middle, new CutoutCorner(corner + from, PlaqueColor.RED), last, last, Vector2.Zero,
                Vector2.Zero));
        }

        // Where on the rim a triangle ends of which only a part is there. Angles are counted from the middle of its
        // side, which is where every second triangle ends and not where it begins.
        private Vector2 Reached(int triangle, float part)
        {
            Vector2 from = rim[triangle], until = rim[(triangle + 1) % TRIANGLES];
            bool isFromMiddle = triangle % 2 == 0;
            Vector2 middle = isFromMiddle ? from : until, corner = isFromMiddle ? until : from;
            double way = Math.Tan((isFromMiddle ? part : 1.0 - part) * ANGLE_OF_TRIANGLE);
            return new Vector2(
                (int)(middle.X + (corner.X - middle.X) * way), (int)(middle.Y + (corner.Y - middle.Y) * way));
        }
    }
}
