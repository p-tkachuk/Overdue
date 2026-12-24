using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>Where a point of a map lies on the picture of a face.</summary>
    internal static class PicturePlace
    {
        /// <summary>The place along one of the finish's two axes, in pixels.</summary>
        public static double Along(Vector4 axis, double x, double y, double z) =>
            x * axis.X + y * axis.Y + z * axis.Z + axis.W;

        /// <summary>The same, rounded once.</summary>
        public static float Along(Vector4 axis, Vector3 point) => (float)Along(axis, point.X, point.Y, point.Z);
    }
}
