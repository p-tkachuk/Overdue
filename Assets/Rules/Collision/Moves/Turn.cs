using System;
using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>How a body is turned about its own zero.</summary>
    internal readonly struct Turn
    {
        private const double RADIANS = Math.PI / 180;

        // Where the body's own axes point in the level.
        private readonly Vector3d x;
        private readonly Vector3d y;
        private readonly Vector3d z;

        /// <param name="angles">
        /// Pitch, yaw and roll in degrees. The roll comes first and turns Y to Z, then the pitch, which turns X to -Z,
        /// and then the yaw, which turns X to Y.
        /// </param>
        public Turn(Vector3 angles)
        {
            (double sinePitch, double cosinePitch) = SineAndCosine(angles.X);
            (double sineYaw, double cosineYaw) = SineAndCosine(angles.Y);
            (double sineRoll, double cosineRoll) = SineAndCosine(angles.Z);

            // What the roll and the pitch make of each axis; the yaw then turns that about Z.
            x = Yawed(cosinePitch, 0, -sinePitch);
            y = Yawed(sineRoll * sinePitch, cosineRoll, sineRoll * cosinePitch);
            z = Yawed(cosineRoll * sinePitch, -sineRoll, cosineRoll * cosinePitch);

            Vector3d Yawed(double alongX, double alongY, double alongZ) => new Vector3d(
                alongX * cosineYaw - alongY * sineYaw, alongX * sineYaw + alongY * cosineYaw, alongZ);
        }

        /// <summary>From the body's own directions to those of the level.</summary>
        public Vector3d Apply(in Vector3d own) => new Vector3d(
            x.X * own.X + y.X * own.Y + z.X * own.Z,
            x.Y * own.X + y.Y * own.Y + z.Y * own.Z,
            x.Z * own.X + y.Z * own.Y + z.Z * own.Z);

        /// <summary>From the directions of the level to the body's own.</summary>
        public Vector3d Undo(in Vector3d inLevel) =>
            new Vector3d(Vector3d.Dot(x, inLevel), Vector3d.Dot(y, inLevel), Vector3d.Dot(z, inLevel));

        private static (double, double) SineAndCosine(double degrees) =>
            (Math.Sin(degrees * RADIANS), Math.Cos(degrees * RADIANS));
    }
}
