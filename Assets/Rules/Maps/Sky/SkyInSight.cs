using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>Which part of the sky shows through the windows that are in sight.</summary>
    internal sealed class SkyInSight
    {
        // How far the box of the sky reaches from the eye along each axis.
        private const float REACH = 4600f;

        // What is left out at each edge of a picture, as a share of it.
        private const float EDGE = 1f / 512;
        private const float EDGE_WHEN_TURNING = 1f / 256;

        private readonly MapSpace space;
        private readonly LeavesInSight leaves;
        private readonly WindowOutline outline;

        // What was found so far for the sides, and the windows that were looked at: one can belong to several leaves.
        private readonly SkyRectangle[] covers = new SkyRectangle[SkySide.ALL.Count];
        private readonly bool[] isDone;

        // The sides of the view, copied, as they are asked for so often.
        private Plane[] view = Array.Empty<Plane>();
        private int viewSides;

        private readonly List<SkyPiece> pieces = new List<SkyPiece>(SkySide.ALL.Count);

        public SkyInSight(MapSpace space, LeavesInSight leaves)
        {
            this.space = space;
            this.leaves = leaves;
            outline = new WindowOutline(space.Windows.MostCorners);
            isDone = new bool[space.Windows.Count];
        }

        /// <param name="sides">The sides of the view.</param>
        /// <returns>The pieces to draw, always in the same list.</returns>
        public IReadOnlyList<SkyPiece> Within(Vector3 eye, IReadOnlyList<Plane> sides, Sky sky)
        {
            TakeView(sides);
            Array.Clear(isDone, 0, isDone.Length);
            Array.Fill(covers, SkyRectangle.Nothing);
            for (int index = 0; index < space.Windows.Leaves.Count; index++)
            {
                int leaf = space.Windows.Leaves[index];
                if (leaves.Has(leaf) && IsInView(space.File.Leaves[leaf]))
                {
                    LookThrough(space.File.Leaves[leaf], eye);
                }
            }

            pieces.Clear();
            bool turns = sky.DegreesPerSecond != 0;
            if (turns && Array.Exists(covers, cover => !cover.IsNothing))
            {
                Array.Fill(covers, SkyRectangle.Whole);
            }

            for (int side = 0; side < covers.Length; side++)
            {
                if (!covers[side].IsNothing)
                {
                    pieces.Add(MakePiece(side, covers[side], turns ? EDGE_WHEN_TURNING : EDGE));
                }
            }

            return pieces;
        }

        private void TakeView(IReadOnlyList<Plane> sides)
        {
            viewSides = sides.Count;
            if (view.Length < viewSides)
            {
                view = new Plane[viewSides];
            }

            for (int side = 0; side < viewSides; side++)
            {
                view[side] = sides[side];
            }
        }

        // Whether some of a leaf's box is in front of each side of the view.
        private bool IsInView(in FileLeaf leaf)
        {
            for (int side = 0; side < viewSides; side++)
            {
                ref readonly Plane plane = ref view[side];
                double farthest = Farthest(plane.Normal.X, leaf.Lowest.X, leaf.Highest.X)
                    + Farthest(plane.Normal.Y, leaf.Lowest.Y, leaf.Highest.Y)
                    + Farthest(plane.Normal.Z, leaf.Lowest.Z, leaf.Highest.Z);
                if (farthest + plane.D < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static double Farthest(double normal, double lowest, double highest) =>
            Math.Max(normal * lowest, normal * highest);

        private void LookThrough(in FileLeaf leaf, Vector3 eye)
        {
            for (int face = leaf.FirstFace; face < leaf.FirstFace + leaf.FaceCount; face++)
            {
                SkyWindow window = space.Windows.OfLeafFace(face);
                if (window == null || isDone[window.Index])
                {
                    continue;
                }

                isDone[window.Index] = true;
                if (!window.IsSeenFromFront(eye))
                {
                    continue;
                }

                outline.Take(window, eye);
                for (int side = 0; side < covers.Length; side++)
                {
                    if (covers[side].IsWhole)
                    {
                        continue;
                    }

                    SkyRectangle cover = outline.CoverOf(SkySide.ALL[side]);
                    if (!cover.IsNothing)
                    {
                        covers[side].Include(cover);
                    }
                }
            }
        }

        private static SkyPiece MakePiece(int side, SkyRectangle cover, float edge)
        {
            var left = (float)cover.Left;
            var right = (float)cover.Right;
            var bottom = (float)cover.Bottom;
            var top = (float)cover.Top;
            return new SkyPiece(
                side, MakeCorner(side, left, top, edge), MakeCorner(side, right, top, edge),
                MakeCorner(side, right, bottom, edge), MakeCorner(side, left, bottom, edge));
        }

        private static SkyCorner MakeCorner(int side, float right, float top, float edge)
        {
            SkySide of = SkySide.ALL[side];
            var onPicture = new Vector2((1 + right) / 2, (1 - top) / 2);
            return new SkyCorner(
                (of.Middle + of.Right * right + of.Top * top) * REACH,
                Vector2.Clamp(onPicture, new Vector2(edge), new Vector2(1 - edge)));
        }
    }
}
