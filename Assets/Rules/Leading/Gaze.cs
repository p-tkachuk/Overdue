using System;
using System.Numerics;

namespace Overdue.Leading
{
    /// <summary>Which way somebody looks: a pitch and a yaw in degrees. A positive pitch looks down.</summary>
    internal readonly struct Gaze
    {
        private const float FULL_CIRCLE = 360f;
        private const float HALF_CIRCLE = 180f;

        public Gaze(float pitch, float yaw)
        {
            Pitch = pitch;
            Yaw = yaw;
        }

        /// <summary>That of a view, without its roll and with a pitch of no more than half a circle.</summary>
        public Gaze(Vector3 angles)
            : this(MathF.IEEERemainder(angles.X, FULL_CIRCLE), angles.Y)
        {
        }

        public float Pitch { get; }

        public float Yaw { get; }

        /// <summary>The same as pitch, yaw and roll.</summary>
        public Vector3 Angles => new Vector3(Pitch, Yaw, 0f);

        /// <summary>The way it looks, of length 1.</summary>
        public Vector3 Ahead
        {
            get
            {
                float down = Pitch * MathF.PI / HALF_CIRCLE;
                float left = Yaw * MathF.PI / HALF_CIRCLE;
                float level = MathF.Cos(down);
                return new Vector3(level * MathF.Cos(left), level * MathF.Sin(left), -MathF.Sin(down));
            }
        }

        /// <summary>With another pitch.</summary>
        public Gaze Pitched(float pitch) => new Gaze(pitch, Yaw);

        /// <summary>With another yaw.</summary>
        public Gaze Yawed(float yaw) => new Gaze(Pitch, yaw);

        /// <summary>
        /// With a pitch that is no farther up or down than this. One that was turned on by more than a circle ends on
        /// the side that it was turned to.
        /// </summary>
        public Gaze Within(float farthest) => Pitched(Math.Clamp(Pitch, -farthest, farthest));

        /// <summary>Turned on by so much.</summary>
        public Gaze Turned(float down, float left) =>
            new Gaze(Pitch + down, MathF.IEEERemainder(Yaw + left, FULL_CIRCLE));

        /// <summary>A share of the way from here to another, the shorter way round.</summary>
        public Gaze Towards(Gaze other, float share) => Turned(
            MathF.IEEERemainder(other.Pitch - Pitch, FULL_CIRCLE) * share,
            MathF.IEEERemainder(other.Yaw - Yaw, FULL_CIRCLE) * share);
    }
}
