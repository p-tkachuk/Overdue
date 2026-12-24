using System;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// An upright cylinder that faces a direction. Places are written relative to it as a share of the radius, an angle
    /// in radians from its direction, and a share of the height.
    /// </summary>
    internal readonly struct Cylinder
    {
        private readonly Vector3 foot;
        private readonly float radius;
        private readonly float height;
        private readonly double facing;

        /// <param name="foot">The middle of its lower end.</param>
        /// <param name="facing">Its direction in radians.</param>
        public Cylinder(Vector3 foot, float radius, float height, double facing)
        {
            this.foot = foot;
            this.radius = radius;
            this.height = height;
            this.facing = facing;
        }

        public Vector3 PlaceOf(Vector3 written) => foot + DirectionOf(written);

        /// <summary>The same without the cylinder's own place, as for a rate.</summary>
        public Vector3 DirectionOf(Vector3 written)
        {
            double angle = facing + written.Y;
            float distance = written.X * radius;
            return new Vector3(
                (float)Math.Cos(angle) * distance, (float)Math.Sin(angle) * distance, written.Z * height);
        }
    }
}
