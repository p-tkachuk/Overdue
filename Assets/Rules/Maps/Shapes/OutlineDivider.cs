using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Overdue.Maps
{
    /// <summary>
    /// Divides outlines into triangles between their corners, so that they cover what lies within once and nothing
    /// outside, as it looks from the front. An outline may turn inwards, touch itself, go out along a line and come
    /// back on it, or be a little uneven.
    /// </summary>
    /// <remarks>
    /// However the corners of an outline are joined to triangles, these cover each point as often as the outline goes
    /// round it, when those that look to the back are taken off. So a division without any of these is right. Of all
    /// that there are the best one is taken: with the least that looks to the back, which is nothing unless the outline
    /// crosses itself, and then with the triangles that are the least thin. That way a corner in the middle of a
    /// straight side gets a triangle that is no mere line. Otherwise the background could shine through between the
    /// face and its neighbour.
    /// </remarks>
    internal sealed class OutlineDivider
    {
        private const int CORNERS = 3;

        // Real faces have some dozens at most. For more, which only a damaged file has, it would take too long.
        private const int MOST_CORNERS = 128;

        // How many triangles are looked at for one map: many times what a real one needs, and one or two seconds' work.
        private const long MOST_LOOKS = 1L << 27;

        // The squares of a triangle's sides by its size say how thin it is. From here on it is a mere line.
        private const double LINE = 1e6;

        // What a square unit that looks to the back costs: more than all lines of an outline.
        private const double BACKWARDS = 1e12;

        // The corners as they look from the front.
        private readonly double[] across = new double[MOST_CORNERS];
        private readonly double[] down = new double[MOST_CORNERS];

        // For each two corners the cost of the best division of what lies between them, and the third corner of the
        // triangle that they have in it.
        private readonly double[] costs = new double[MOST_CORNERS * MOST_CORNERS];
        private readonly int[] thirds = new int[MOST_CORNERS * MOST_CORNERS];

        private long looksLeft = MOST_LOOKS;

        /// <param name="outline">Its corners. The front is where they are clockwise.</param>
        /// <returns>The indices of three corners for each triangle, clockwise too. Mere lines are left out.</returns>
        public IReadOnlyList<int> Divide(IReadOnlyList<Vector3> outline)
        {
            int count = outline.Count;
            var triangles = new List<int>((count - 2) * CORNERS);
            long looks = (long)count * count * count / (CORNERS * 2);
            if (count > MOST_CORNERS || looks > looksLeft)
            {
                AddFan(count, triangles);
                return triangles;
            }

            looksLeft -= looks;
            LookFrom(FrontOf(outline), outline);
            for (int distance = 1; distance < count; distance++)
            {
                for (int first = 0; first + distance < count; first++)
                {
                    FindThird(first, first + distance, count);
                }
            }

            Add(0, count - 1, count, triangles);
            return triangles;
        }

        private static void AddFan(int count, List<int> triangles)
        {
            for (int corner = 1; corner < count - 1; corner++)
            {
                triangles.Add(0);
                triangles.Add(corner);
                triangles.Add(corner + 1);
            }
        }

        // Where an outline looks to, from where it is seen the largest. The plane that the file has for a face does not
        // always fit it.
        private static Vector3 FrontOf(IReadOnlyList<Vector3> outline)
        {
            double x = 0;
            double y = 0;
            double z = 0;
            for (int corner = 1; corner < outline.Count - 1; corner++)
            {
                Vector3 one = outline[corner] - outline[0];
                Vector3 next = outline[corner + 1] - outline[0];
                x += (double)next.Y * one.Z - (double)next.Z * one.Y;
                y += (double)next.Z * one.X - (double)next.X * one.Z;
                z += (double)next.X * one.Y - (double)next.Y * one.X;
            }

            double size = Math.Sqrt(x * x + y * y + z * z);
            return new Vector3((float)(x / size), (float)(y / size), (float)(z / size));
        }

        private void LookFrom(Vector3 front, IReadOnlyList<Vector3> outline)
        {
            // Any direction will do that is not nearly that of the front.
            Vector3 size = Vector3.Abs(front);
            Vector3 other = size.X <= size.Y && size.X <= size.Z ? Vector3.UnitX
                : size.Y <= size.Z ? Vector3.UnitY : Vector3.UnitZ;
            Vector3 right = Vector3.Normalize(Vector3.Cross(front, other));
            Vector3 below = Vector3.Normalize(Vector3.Cross(right, front));
            for (int corner = 0; corner < outline.Count; corner++)
            {
                across[corner] = Along(right, outline[corner]);
                down[corner] = Along(below, outline[corner]);
            }
        }

        private static double Along(Vector3 direction, Vector3 place) =>
            (double)direction.X * place.X + (double)direction.Y * place.Y + (double)direction.Z * place.Z;

        // Finds the best division between two corners, when those between nearer ones are known. Nearly all the time
        // goes into this.
        private void FindThird(int first, int last, int count)
        {
            double least = first + 1 == last ? 0 : double.PositiveInfinity;
            int best = first + 1;
            for (int third = first + 1; third < last; third++)
            {
                double cost = costs[first * count + third] + costs[third * count + last];
                if (cost < least)
                {
                    cost += CostOf(first, third, last);
                    if (cost < least)
                    {
                        least = cost;
                        best = third;
                    }
                }
            }

            costs[first * count + last] = least;
            thirds[first * count + last] = best;
        }

        // How thin a triangle is, up to that of a line, or much more when it looks to the back.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private double CostOf(int first, int second, int third)
        {
            double acrossSecond = across[second] - across[first];
            double downSecond = down[second] - down[first];
            double acrossThird = across[third] - across[first];
            double downThird = down[third] - down[first];
            double size = (acrossSecond * downThird - downSecond * acrossThird) / 2;
            double sides = 2 * (acrossSecond * acrossSecond + downSecond * downSecond
                + acrossThird * acrossThird + downThird * downThird
                - acrossSecond * acrossThird - downSecond * downThird);
            return size < 0 ? LINE - size * BACKWARDS : sides < size * LINE ? sides / size : LINE;
        }

        private void Add(int first, int last, int count, List<int> triangles)
        {
            if (first + 1 >= last)
            {
                return;
            }

            int third = thirds[first * count + last];
            if (CostOf(first, third, last) < LINE)
            {
                triangles.Add(first);
                triangles.Add(third);
                triangles.Add(last);
            }

            Add(first, third, count, triangles);
            Add(third, last, count, triangles);
        }
    }
}
