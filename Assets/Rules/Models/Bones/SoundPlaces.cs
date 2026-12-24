using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Overdue.Models
{
    /// <summary>
    /// Keeps out places that no model has. They come of files whose frames run on into something else.
    /// </summary>
    internal static class SoundPlaces
    {
        private const float FARTHEST = 1e7f;

        /// <summary>False for what is too far off, or no number.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsSound(this Vector3 place) =>
            Math.Abs(place.X) <= FARTHEST && Math.Abs(place.Y) <= FARTHEST && Math.Abs(place.Z) <= FARTHEST;

        /// <summary>The place, or the origin for one that is not sound.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 OrOrigin(this Vector3 place) => place.IsSound() ? place : default;
    }
}
