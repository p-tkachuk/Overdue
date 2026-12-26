using System;
using System.Numerics;

namespace Overdue.Orders
{
    /// <summary>The three ways that belong to angles, each of length 1: ahead, to the right and up.</summary>
    internal readonly struct Ways
    {
        private const double RADIANS = Math.PI / 180.0;

        /// <param name="angles">Pitch, yaw and roll in degrees.</param>
        public Ways(Vector3 angles)
        {
            var pitch = new Turn(angles.X);
            var yaw = new Turn(angles.Y);
            var roll = new Turn(angles.Z);
            Ahead = Turned(Vector3.UnitX, pitch, yaw, roll);
            Right = Turned(-Vector3.UnitY, pitch, yaw, roll);
            Up = Turned(Vector3.UnitZ, pitch, yaw, roll);
        }

        public Vector3 Ahead { get; }

        public Vector3 Right { get; }

        public Vector3 Up { get; }

        // The roll comes first and lowers the right side, then the pitch lowers the front, and at last the yaw turns
        // the front to the left.
        private static Vector3 Turned(Vector3 way, in Turn pitch, in Turn yaw, in Turn roll)
        {
            double x = way.X;
            double y = way.Y;
            double z = way.Z;
            roll.Move(ref y, ref z);
            pitch.Move(ref z, ref x);
            yaw.Move(ref x, ref y);
            return new Vector3((float)x, (float)y, (float)z);
        }

        // A turn that takes one axis towards another one.
        private readonly struct Turn
        {
            private readonly double cosine;
            private readonly double sine;

            public Turn(double degrees)
            {
                cosine = Math.Cos(degrees * RADIANS);
                sine = Math.Sin(degrees * RADIANS);
            }

            public void Move(ref double along, ref double towards)
            {
                double before = along;
                along = before * cosine - towards * sine;
                towards = before * sine + towards * cosine;
            }
        }
    }
}
