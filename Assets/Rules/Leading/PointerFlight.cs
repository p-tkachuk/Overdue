using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Leading
{
    /// <summary>What the floating pointer is over.</summary>
    internal enum Under
    {
        Nothing,
        OutOfReach,
        InReach,
    }

    /// <summary>Moves the floating pointer in one level: where it is, how it turns and the trail behind it.</summary>
    internal sealed class PointerFlight
    {
        // It stands before what is met by a tenth of the way, but never nearer than so much of the line.
        private const float BEFORE_IT = 0.9f;
        private const float NEAREST = 0.05f;

        // What it takes off in a frame of the way that it is too near.
        private const float AWAY_IN_A_FRAME = 0.2f;

        private const float SCALE_BY_SHARE = 1.75f;
        private const float SCALE_AT_VIEW = 0.55f;
        private const float SMALLEST = 1;

        private const float PITCH_OF_VIEW = -0.5f;
        private const float ROUND = 360;
        private const float HALF_ROUND = 180;

        // In degrees a second.
        private const double SPIN = 500;

        // In degrees, and in radians a second.
        private const double SWING = 50;
        private const double SWING_PACE = 6;

        private readonly FloatingPointer floating;
        private readonly PointerLean lean = new PointerLean();

        // How far along the line it is.
        private float share = NEAREST;

        // Where on the picture the mouse was in the frame before, from the left; null when there was no pointer.
        private float? across;

        public PointerFlight(FloatingPointer floating)
        {
            this.floating = floating;
            Hide();
        }

        /// <summary>There is no pointer in this frame.</summary>
        public void Hide()
        {
            floating.IsShown = false;
            floating.Trail.Clear();
            across = null;
        }

        /// <summary>The time stands still in this frame, and all stays as it is but the mouse.</summary>
        public void Rest(float nowAcross) => across = across.HasValue ? nowAcross : across;

        /// <summary>One frame with a pointer.</summary>
        /// <param name="line">What it floats on.</param>
        /// <param name="met">How much of the line is free.</param>
        /// <param name="nowAcross">Where on the picture the mouse is, from the left.</param>
        /// <param name="view">The angles of the view.</param>
        public void Float(in SightLine line, float met, float nowAcross, Vector3 view, Under under, double now)
        {
            lean.Move((int)MathF.Round(nowAcross - (across ?? nowAcross)));
            across = nowAcross;

            float wanted = MathF.Max(met * BEFORE_IT, NEAREST);
            share = wanted < share ? wanted : share + (wanted - share) * AWAY_IN_A_FRAME;

            floating.IsShown = true;
            floating.Place = line.At(share);
            floating.Scale = MathF.Max(share * SCALE_BY_SHARE + SCALE_AT_VIEW, SMALLEST);
            floating.Angles = new Vector3(
                MathF.IEEERemainder(view.X, ROUND) * PITCH_OF_VIEW, view.Y + HALF_ROUND, RollOver(under, now));
        }

        /// <summary>Goes on with the trail, or takes it away.</summary>
        public void Trail(bool isWanted)
        {
            List<Vector3> trail = floating.Trail;
            if (!isWanted)
            {
                trail.Clear();
                return;
            }

            // The last one goes first, so that the list never grows.
            if (trail.Count == FloatingPointer.LONGEST_TRAIL)
            {
                trail.RemoveAt(trail.Count - 1);
            }

            trail.Insert(0, floating.Place);
        }

        private float RollOver(Under under, double now) => under switch
        {
            Under.InReach => (float)(now * SPIN % ROUND),
            Under.OutOfReach => (float)(Math.Sin(now * SWING_PACE) * SWING),
            _ => lean.Degrees,
        };
    }
}
