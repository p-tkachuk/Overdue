using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>
    /// Cuts faces of water into pieces, so that there are corners enough for waves. The cuts of all faces are at the
    /// same places, so neighbours stay together when they move.
    /// </summary>
    internal sealed class WaterCutter
    {
        private const double PIECE_SIDE = 64;

        // No cut leaves less than this on either side.
        private const double NARROWEST = 8;

        // A corner this near to a cut lies on it, so that there are no two corners at nearly the same place.
        private const float ON_CUT = 0.01f;

        private const int AXES = 3;

        // Many times what a map can use that is all water. A damaged one could go on for ever.
        private const int MOST_CORNERS = 1 << 21;

        private int cornersLeft = MOST_CORNERS;

        /// <param name="outline">The corners of a face, clockwise.</param>
        /// <returns>The corners of each piece, clockwise too.</returns>
        /// <exception cref="InvalidDataException">The water of the map has too many pieces.</exception>
        public IReadOnlyList<Vector3[]> Cut(IReadOnlyList<Vector3> outline)
        {
            var whole = new Vector3[outline.Count];
            for (int corner = 0; corner < whole.Length; corner++)
            {
                whole[corner] = outline[corner];
            }

            var pieces = new List<Vector3[]> { whole };
            for (int axis = 0; axis < AXES; axis++)
            {
                var smaller = new List<Vector3[]>();
                foreach (Vector3[] piece in pieces)
                {
                    CutAcross(axis, piece, smaller);
                }

                pieces = smaller;
            }

            return pieces;
        }

        private static float Along(int axis, Vector3 place) => axis == 0 ? place.X : axis == 1 ? place.Y : place.Z;

        private void CutAcross(int axis, Vector3[] piece, List<Vector3[]> pieces)
        {
            double lowest = double.PositiveInfinity;
            double highest = double.NegativeInfinity;
            foreach (Vector3 corner in piece)
            {
                lowest = Math.Min(lowest, Along(axis, corner));
                highest = Math.Max(highest, Along(axis, corner));
            }

            double cut = Math.Ceiling((lowest + NARROWEST) / PIECE_SIDE) * PIECE_SIDE;
            for (; highest - cut >= NARROWEST; cut += PIECE_SIDE)
            {
                Vector3[] below = Side(axis, piece, (float)cut, -1);
                piece = Side(axis, piece, (float)cut, 1);
                pieces.Add(below);
                cornersLeft -= below.Length + piece.Length;
                FormatGuard.Require(cornersLeft >= 0, "The map has too much water.");
            }

            pieces.Add(piece);
        }

        // What lies on one side of a cut: below it for -1, above it for 1.
        private static Vector3[] Side(int axis, Vector3[] piece, float cut, int side)
        {
            var corners = new List<Vector3>(piece.Length + 2);
            Vector3 before = piece[piece.Length - 1];
            int sideBefore = SideOf(axis, before, cut);
            foreach (Vector3 corner in piece)
            {
                int sideOfCorner = SideOf(axis, corner, cut);
                if (sideBefore * sideOfCorner < 0)
                {
                    // Always from below to above: the neighbour goes along this side the other way.
                    corners.Add(sideBefore < 0 ? Cross(axis, before, corner, cut) : Cross(axis, corner, before, cut));
                }

                if (sideOfCorner != -side)
                {
                    corners.Add(corner);
                }

                before = corner;
                sideBefore = sideOfCorner;
            }

            return corners.ToArray();
        }

        private static int SideOf(int axis, Vector3 corner, float cut)
        {
            float distance = Along(axis, corner) - cut;
            return distance > ON_CUT ? 1 : distance < -ON_CUT ? -1 : 0;
        }

        // Where the line between two corners meets a cut.
        private static Vector3 Cross(int axis, Vector3 below, Vector3 above, float cut)
        {
            float share = (cut - Along(axis, below)) / (Along(axis, above) - Along(axis, below));
            Vector3 place = below + (above - below) * share;
            return new Vector3(axis == 0 ? cut : place.X, axis == 1 ? cut : place.Y, axis == 2 ? cut : place.Z);
        }
    }
}
