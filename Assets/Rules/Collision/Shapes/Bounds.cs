using System.Numerics;

namespace Overdue.Collision
{
    /// <summary>An upright box around something.</summary>
    internal readonly struct Bounds
    {
        public readonly Vector3 Lowest;
        public readonly Vector3 Highest;

        public Bounds(Vector3 lowest, Vector3 highest)
        {
            Lowest = lowest;
            Highest = highest;
        }

        public Vector3 Middle => (Lowest + Highest) / 2;

        public Bounds With(in Bounds other) =>
            new Bounds(Vector3.Min(Lowest, other.Lowest), Vector3.Max(Highest, other.Highest));
    }
}
