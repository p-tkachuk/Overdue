using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>The squares of a beam that is one jagged band, with other jags in every frame.</summary>
    internal static class Lightning
    {
        /// <summary>The most points a band has, both ends counted, and how many it has when it does not say.</summary>
        private const int MOST_POINTS = 12;

        /// <summary>The fewest points that reach from the source to the target.</summary>
        private const int FEWEST_POINTS = 2;

        /// <summary>How far the points stray when the second radius is 0.</summary>
        private const float USUAL_STRAY = 34f;

        /// <summary>How many times as wide as the band its glow is.</summary>
        private const float GLOW_WIDTH = 3f;

        /// <param name="random">Gives a new number from 0 to 1 at each call.</param>
        public static IReadOnlyList<BeamSquare> Squares(BeamLook look, in BeamMoment now, Func<float> random)
        {
            if (now.Radius <= 0f)
            {
                return Array.Empty<BeamSquare>();
            }

            BeamCut[] cuts = Cuts(now, Points(look, now, random));
            int stretches = cuts.Length - 1;
            bool glows = look.Has(BeamFlags.Glows);
            var squares = new BeamSquare[glows ? 2 * stretches : stretches];
            for (int stretch = 0; stretch < stretches; stretch++)
            {
                BeamCut begin = cuts[stretch];
                BeamCut end = cuts[stretch + 1];
                squares[stretch] = now.Square(begin, end, stretch, now.Picture);
                if (glows)
                {
                    squares[stretches + stretch] = now.Square(
                        begin.Glow(GLOW_WIDTH), end.Glow(GLOW_WIDTH), stretch, now.Picture);
                }
            }

            return squares;
        }

        /// <summary>The points the band runs over, from the source to the target.</summary>
        private static Vector3[] Points(BeamLook look, in BeamMoment now, Func<float> random)
        {
            var stray = new Vector3(look.SecondRadius > 0 ? look.SecondRadius - 1 : USUAL_STRAY);
            var points = new Vector3[PointsOf(look)];
            int last = points.Length - 1;
            points[0] = now.Source;
            points[last] = now.Target;
            for (int point = 1; point < last; point++)
            {
                Vector3 onLine = Vector3.Lerp(now.Source, now.Target, (float)point / last);
                points[point] = onLine + RandomSpread.Within(stray, random);
            }

            return points;
        }

        /// <summary>
        /// The cuts at the points. Each is straight across the stretch that begins there, so that a steep stretch is as
        /// wide as any other; the last is across the one that ends there.
        /// </summary>
        private static BeamCut[] Cuts(in BeamMoment now, Vector3[] points)
        {
            // The radius is the width of the whole band.
            float reach = now.Radius / 2f;
            var cuts = new BeamCut[points.Length];
            int last = points.Length - 1;
            Vector3 side = now.Side;
            for (int point = 0; point < last; point++)
            {
                side = Continued(side, now.SideOf(points[point], points[point + 1]));
                cuts[point] = new BeamCut(points[point], side * reach, now.Alpha);
            }

            cuts[last] = new BeamCut(points[last], side * reach, now.Alpha);
            return cuts;
        }

        /// <summary>
        /// The next stretch's side, taken the way round that is nearer to the side before: else the band would cross
        /// itself where it turns back. A stretch that the eye sees along its line has no side of its own.
        /// </summary>
        private static Vector3 Continued(Vector3 before, Vector3 next)
        {
            if (next == Vector3.Zero)
            {
                return before;
            }

            return Vector3.Dot(before, next) < 0f ? -next : next;
        }

        private static int PointsOf(BeamLook look) =>
            look.Points == 0 || look.Points > MOST_POINTS ? MOST_POINTS : Math.Max(FEWEST_POINTS, look.Points);
    }
}
