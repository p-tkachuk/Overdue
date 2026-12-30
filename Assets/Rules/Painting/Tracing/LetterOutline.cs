using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// Makes of the border of a letter's pixels the outline that they stand for. Only a stair becomes a slant, which is
    /// straight. Every other side and every other corner stays where the game has it, and so does a single step between
    /// two long sides.
    /// </summary>
    internal sealed class LetterOutline
    {
        // The longest side between two steps that is still a part of their stair, and beside a step that has no other
        // step near it.
        private const float LONGEST_IN_STAIR = 4f, LONGEST_BESIDE_ONE = 2f;

        // A slant crosses each side of its stair nearer to the corner that sticks out than to the other one, by so much
        // of half the side. With the root of 2 less 1, a slant of pixels that touch by their corners alone is as thick as
        // a straight stroke of them, and nearly nothing of a pixel is cut off.
        private const float LEAN = 0.414f;

        private readonly List<Side> sides = new List<Side>();
        private readonly List<Vector2> places = new List<Vector2>();

        /// <summary>Gives the outline of one way round, piece by piece.</summary>
        /// <param name="line">Takes the beginning and the end of each piece, which is straight.</param>
        public void Draw(IReadOnlyList<BorderCorner> corners, Action<Vector2, Vector2> line)
        {
            FindSides(corners);
            FindSteps();
            FindCrossings();
            places.Clear();
            for (int index = 0; index < sides.Count; index++)
            {
                // A slant goes from the side before a corner to the one behind it.
                if (IsCut(index))
                {
                    places.Add(Of(index - 1).Last);
                    places.Add(sides[index].First);
                }
                else
                {
                    places.Add(sides[index].From);
                }
            }

            for (int index = 0; index < places.Count; index++)
            {
                Vector2 from = places[index], to = places[(index + 1) % places.Count];
                if (from != to)
                {
                    line(from, to);
                }
            }
        }

        private void FindSides(IReadOnlyList<BorderCorner> corners)
        {
            sides.Clear();
            for (int index = 0; index < corners.Count; index++)
            {
                BorderCorner from = corners[index], to = corners[(index + 1) % corners.Count];
                var way = new Vector2(to.X - from.X, to.Y - from.Y);
                float length = Math.Abs(way.X + way.Y);
                sides.Add(new Side
                {
                    From = new Vector2(from.X, from.Y), Way = way / length, Length = length, Corner = from,
                    IsBetween = from.IsInner != to.IsInner,
                });
            }
        }

        // A step is a side of one pixel in a stair: beside another one, or with a short side between them, or alone
        // between two sides that are short. Beside the end of a stroke of one pixel it is a step only together with
        // another one, for a single pixel that stands out of a stroke is no stair, as on top of a "$".
        private void FindSteps()
        {
            for (int index = 0; index < sides.Count; index++)
            {
                Side before = Of(index - 1), side = sides[index], after = Of(index + 1);
                side.IsStep = side.IsOfOnePixel && (
                    (after.IsOfOnePixel && IsStairAt(index + 1))
                    || (before.IsOfOnePixel && IsStairAt(index))
                    || (!before.IsEnd && GoesOnBehind(after, index + 2, index + 3))
                    || (!after.IsEnd && GoesOnBehind(before, index - 2, index - 3))
                    || (before.IsBetween && after.IsBetween
                        && Math.Max(before.Length, after.Length) <= LONGEST_BESIDE_ONE));
            }
        }

        // Whether the two sides of one pixel at a corner are steps. Where they have a stroke's end on either hand, two
        // strokes only meet, as in a "t" or a "+", unless both ends are wider than a pixel: that is a corner made round.
        private bool IsStairAt(int corner)
        {
            Side before = Of(corner - 2), after = Of(corner + 1);
            return Of(corner).Corner.IsLoose || before.IsBetween || after.IsBetween
                || Math.Min(before.Length, after.Length) > 1f;
        }

        // Whether behind a side that is short there is another step, at which no stroke ends either.
        private bool GoesOnBehind(Side between, int step, int behind) =>
            IsInStair(between) && Of(step).IsOfOnePixel && !Of(behind).IsEnd;

        private static bool IsInStair(Side side) => side.IsBetween && side.Length <= LONGEST_IN_STAIR;

        private void FindCrossings()
        {
            for (int index = 0; index < sides.Count; index++)
            {
                Side side = sides[index];
                bool isCutFirst = IsCut(index), isCutLast = IsCut(index + 1);
                if (IsInStair(side) && isCutFirst && isCutLast)
                {
                    // In one place, of which the slants on both hands are a part.
                    float fromOuter = side.Length * (1f - LEAN) / 2f;
                    side.First = side.Last = side.At(side.Corner.IsInner ? side.Length - fromOuter : fromOuter);
                    continue;
                }

                // A side at which a stair ends, or two of them: a slant leaves it as if the stair went on.
                float most = isCutFirst && isCutLast ? side.Length / 2f : side.Length;
                if (isCutFirst)
                {
                    side.First = side.At(Math.Min(most, Reach(side, side.Corner, Of(index - 1), Of(index - 2))));
                }

                if (isCutLast)
                {
                    float reach = Reach(side, Of(index + 1).Corner, Of(index + 1), Of(index + 2));
                    side.Last = side.At(side.Length - Math.Min(most, reach));
                }
            }
        }

        // How far from a corner a slant meets a side that is no part of its stair. The side is taken to be as long as the
        // last one of the stair that goes its way: that is behind the step, which is the other side at the corner.
        private static float Reach(Side side, BorderCorner corner, Side step, Side last)
        {
            float length = step.Length == 1f && IsInStair(last) ? Math.Min(side.Length, last.Length) : 1f;
            return length * (corner.IsInner ? 1f + LEAN : 1f - LEAN) / 2f;
        }

        // Whether the corner at which a side begins is cut off, or filled up.
        private bool IsCut(int index) => Of(index).Corner.IsLoose || Of(index).IsStep || Of(index - 1).IsStep;

        private Side Of(int index) => sides[(index % sides.Count + sides.Count) % sides.Count];

        /// <summary>A straight piece of the border, from one corner to the next.</summary>
        private sealed class Side
        {
            public Vector2 From { get; set; }

            public Vector2 Way { get; set; }

            public float Length { get; set; }

            /// <summary>The one at which it begins.</summary>
            public BorderCorner Corner { get; set; }

            /// <summary>Whether the border turns to one hand at its beginning and to the other at its end.</summary>
            public bool IsBetween { get; set; }

            public bool IsStep { get; set; }

            /// <summary>Where a slant meets it that cuts off the corner at its beginning.</summary>
            public Vector2 First { get; set; }

            /// <summary>The same for the corner at its end.</summary>
            public Vector2 Last { get; set; }

            public bool IsOfOnePixel => IsBetween && Length == 1f;

            /// <summary>Whether a stroke of one pixel ends here.</summary>
            public bool IsEnd => !IsBetween && Length == 1f;

            /// <summary>The place so far from its beginning.</summary>
            public Vector2 At(float far) => From + Way * far;
        }
    }
}
