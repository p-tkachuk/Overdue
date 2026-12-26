using System.Numerics;

namespace Overdue.Orders
{
    /// <summary>How far two places are apart, as a square.</summary>
    internal static class Distance
    {
        public static double SquaredOverGround(Vector3 from, Vector3 to) =>
            Square(to.X - from.X) + Square(to.Y - from.Y);

        public static double SquaredInSpace(Vector3 from, Vector3 to) =>
            SquaredOverGround(from, to) + Square(to.Z - from.Z);

        private static double Square(double length) => length * length;
    }
}
