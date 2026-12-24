using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>A bright line between two things, from its first frame to its last.</summary>
    internal sealed class Beam : IBeam
    {
        /// <summary>
        /// The share of its time that a beam may lack and still have used it up. A frame's seconds are not exact, so that
        /// thirty tenths of a second can come to a little less than three seconds.
        /// </summary>
        private const double SLACK = 0.000001;

        private readonly BeamLook look;

        /// <summary>In seconds, and finer than a frame's, so that adding up many frames loses nothing.</summary>
        private double age;

        /// <summary>Whether its time is used up or it was killed.</summary>
        private bool isGone;

        public Beam(BeamLook look, string sourceSpot, string targetSpot, string target, int? targetActor)
        {
            this.look = look;
            SourceSpot = sourceSpot;
            TargetSpot = targetSpot;
            Target = target;
            TargetActor = targetActor;
        }

        public string SourceSpot { get; }

        public string TargetSpot { get; }

        public string Target { get; }

        public int? TargetActor { get; }

        public int Picture => look.Picture;

        /// <summary>How much of the beam's time has passed, 0 to 1.</summary>
        private float Passed => look.Seconds > 0f ? (float)Math.Min(1, age / look.Seconds) : 0f;

        public bool Step(float frameSeconds)
        {
            if (!isGone && !look.Has(BeamFlags.IsEndless))
            {
                age += frameSeconds;
                isGone = age >= look.Seconds * (1 - SLACK);
            }

            return !isGone;
        }

        public void Kill()
        {
            isGone = true;
        }

        public IReadOnlyList<BeamSquare> Squares(Vector3 source, Vector3 target, BeamSurroundings surroundings)
        {
            if (isGone)
            {
                return Array.Empty<BeamSquare>();
            }

            var picture = new BeamPicture(look, Vector3.Distance(source, target), surroundings);
            var now = new BeamMoment(
                source, target, Vector3.Lerp(look.Color, look.SecondColor, Passed), AlphaNow(), RadiusNow(), picture,
                surroundings.Eye);
            if (!now.IsSeen)
            {
                return Array.Empty<BeamSquare>();
            }

            return look.Has(BeamFlags.IsLightning)
                ? Lightning.Squares(look, now, surroundings.Random)
                : StraightBeam.Squares(look, now);
        }

        private float AlphaNow() => look.Has(BeamFlags.Fades) ? look.Alpha * (1f - Passed) : look.Alpha;

        private float RadiusNow()
        {
            if (look.Has(BeamFlags.Grows))
            {
                return look.Radius * Passed;
            }

            return look.Has(BeamFlags.Shrinks) ? look.Radius * (1f - Passed) : look.Radius;
        }
    }
}
