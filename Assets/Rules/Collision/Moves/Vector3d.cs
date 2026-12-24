using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>
    /// A <see cref="Vector3"/> in double precision. Some thousand units from the middle, single precision is too coarse
    /// to tell what is a thousandth nearer.
    /// </summary>
    internal readonly struct Vector3d
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Z;

        public Vector3d(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static implicit operator Vector3d(Vector3 vector) => new Vector3d(vector.X, vector.Y, vector.Z);

        public static Vector3d operator +(in Vector3d a, in Vector3d b) =>
            new Vector3d(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Vector3d operator -(in Vector3d a, in Vector3d b) =>
            new Vector3d(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Vector3d operator *(in Vector3d vector, double factor) =>
            new Vector3d(vector.X * factor, vector.Y * factor, vector.Z * factor);

        public static double Dot(in Vector3d a, in Vector3d b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vector3d Cross(in Vector3d a, in Vector3d b) =>
            new Vector3d(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public Vector3 ToSingle() => new Vector3((float)X, (float)Y, (float)Z);
    }
}
