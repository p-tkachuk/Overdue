using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>
    /// The shape of an arrow: a head like a pyramid on its tip, and a stem behind it. It shows the way to a spot, and
    /// stands on the spots that are free.
    /// </summary>
    internal sealed class MarkShape
    {
        private const float HEAD = 5f, STEM = 2f, STEM_END = 15f;

        // How bright what looks away from the tip is.
        private const float BACK = 0.3f;

        // The corners of a square, 1 from its middle, and how bright the side is that looks away from the edge between
        // a corner and the next one. They go round with the clock when the tip is below.
        private static readonly IReadOnlyList<(Vector2 Corner, float Shade)> ROUND = new[]
        {
            (new Vector2(-1f, -1f), 0.6f), (new Vector2(-1f, 1f), 0.9f), (new Vector2(1f, 1f), 0.8f),
            (new Vector2(1f, -1f), 0.4f),
        };

        private readonly MarkPieces pieces;
        private readonly Side[] sides = Make().ToArray();

        public MarkShape(MarkPieces pieces)
        {
            this.pieces = pieces;
        }

        /// <summary>Adds one.</summary>
        /// <param name="color">What its sides have of it goes by where they look. The alpha is that of all.</param>
        /// <param name="tip">Where its tip is.</param>
        /// <param name="u">Its first direction, as long as 1 of the shape is there.</param>
        /// <param name="v">Its second one, to the left of the first as seen from the end of the stem.</param>
        /// <param name="w">From the tip to the stem.</param>
        public void Add(in Vector4 color, Vector3 tip, Vector3 u, Vector3 v, Vector3 w)
        {
            foreach (Side side in sides)
            {
                pieces.Add(
                    new Vector4(color.X * side.Shade, color.Y * side.Shade, color.Z * side.Shade, color.W),
                    At(side.First), At(side.Second), At(side.Third), At(side.Fourth));
            }

            Vector3 At(Vector3 corner) => tip + u * corner.X + v * corner.Y + w * corner.Z;
        }

        // In the order in which they are painted. Each goes round against the clock as seen from outside.
        private static IEnumerable<Side> Make()
        {
            for (int at = 0; at < ROUND.Count; at++)
            {
                Vector3 end = Corner(at + 1, HEAD, HEAD);
                yield return new Side(ROUND[at].Shade, Vector3.Zero, Corner(at, HEAD, HEAD), end, end);
            }

            for (int at = 0; at < ROUND.Count; at++)
            {
                yield return new Side(
                    BACK, Corner(at, HEAD, HEAD), Corner(at, STEM, HEAD), Corner(at + 1, STEM, HEAD),
                    Corner(at + 1, HEAD, HEAD));
            }

            for (int at = 0; at < ROUND.Count; at++)
            {
                yield return new Side(
                    ROUND[at].Shade, Corner(at + 1, STEM, HEAD), Corner(at, STEM, HEAD), Corner(at, STEM, STEM_END),
                    Corner(at + 1, STEM, STEM_END));
            }

            int last = ROUND.Count - 1;
            yield return new Side(
                BACK, Corner(last, STEM, STEM_END), Corner(last - 1, STEM, STEM_END), Corner(1, STEM, STEM_END),
                Corner(0, STEM, STEM_END));
        }

        // One of a square that is so far from its middle to its sides, and so far behind the tip.
        private static Vector3 Corner(int at, float half, float behind) =>
            new Vector3(ROUND[at % ROUND.Count].Corner * half, behind);

        private readonly struct Side
        {
            public Side(float shade, Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
            {
                Shade = shade;
                First = first;
                Second = second;
                Third = third;
                Fourth = fourth;
            }

            public float Shade { get; }

            public Vector3 First { get; }

            public Vector3 Second { get; }

            public Vector3 Third { get; }

            public Vector3 Fourth { get; }
        }
    }
}
