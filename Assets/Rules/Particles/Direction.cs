using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>Makes ways 1 long.</summary>
    internal static class Direction
    {
        // What is shorter than this is taken for nothing: a difference that comes from the rounding of numbers.
        private const float NOTHING = 0.000001f;

        /// <param name="one">The same way, 1 long; nothing for one without any length.</param>
        /// <returns>Whether it has a length.</returns>
        public static bool TryMake(Vector3 way, out Vector3 one)
        {
            float length = way.Length();
            bool isThere = length > NOTHING;
            one = isThere ? way / length : Vector3.Zero;
            return isThere;
        }
    }
}
