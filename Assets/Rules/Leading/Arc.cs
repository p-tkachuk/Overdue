using System;

namespace Overdue.Leading
{
    /// <summary>A part of a circle that an angle is kept in, in degrees.</summary>
    internal readonly struct Arc
    {
        private const float FULL_CIRCLE = 360f;

        private readonly float first;
        private readonly float length;

        /// <param name="first">Where it begins.</param>
        /// <param name="length">
        /// How far it goes on from there to higher angles. With 0, or with a full circle or more, every angle is in it.
        /// </param>
        public Arc(float first, float length)
        {
            this.first = first;
            this.length = length;
        }

        // Whether every angle is in it.
        private bool IsAll => !(length > 0f && length < FULL_CIRCLE);

        /// <summary>The angle itself, or the nearer end of the arc for one that is beyond it.</summary>
        public float Keep(float angle)
        {
            if (IsAll)
            {
                return angle;
            }

            float on = (angle - first) % FULL_CIRCLE;
            on = on < 0f ? on + FULL_CIRCLE : on;
            if (on <= length)
            {
                return angle;
            }

            float beyondLast = on - length;
            float beforeFirst = FULL_CIRCLE - on;
            return beyondLast < beforeFirst ? first + length : first;
        }

        /// <summary>
        /// The same for a pitch, which does not go round: one that was turned beyond the arc ends where it left it.
        /// </summary>
        public float KeepPitch(float pitch)
        {
            if (IsAll)
            {
                return MathF.IEEERemainder(pitch, FULL_CIRCLE);
            }

            // The arc may be written as higher angles, such as from 300 on for from -60 on.
            float middle = MathF.IEEERemainder(first + length / 2f, FULL_CIRCLE);
            return Math.Clamp(pitch, middle - length / 2f, middle + length / 2f);
        }
    }
}
