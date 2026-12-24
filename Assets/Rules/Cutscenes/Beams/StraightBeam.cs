using System;
using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    /// <summary>The squares of a beam that is one straight band.</summary>
    internal static class StraightBeam
    {
        /// <summary>How many times as wide as the band its glow is.</summary>
        private const float GLOW_WIDTH = 2f;

        public static IReadOnlyList<BeamSquare> Squares(BeamLook look, in BeamMoment now)
        {
            // Two radii that are the same stay so while the first grows or shrinks.
            float targetRadius = look.SecondRadius == look.Radius ? now.Radius : look.SecondRadius;
            if (now.Radius <= 0f && targetRadius <= 0f)
            {
                return Array.Empty<BeamSquare>();
            }

            var source = new BeamCut(
                now.Source, now.Side * now.Radius, look.Has(BeamFlags.IsClearAtSource) ? 0f : now.Alpha);
            var target = new BeamCut(
                now.Target, now.Side * targetRadius, look.Has(BeamFlags.IsClearAtTarget) ? 0f : now.Alpha);
            BeamSquare band = now.Square(source, target, 0, now.Picture);
            return look.Has(BeamFlags.Glows)
                ? new[] { band, now.Square(source.Glow(GLOW_WIDTH), target.Glow(GLOW_WIDTH), 0, BeamPicture.NONE) }
                : new[] { band };
        }
    }
}
