using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>What the words of a spot's block say about the ground.</summary>
    internal static class SpotWords
    {
        private const string AREA = "areaname";
        private const string SHELTER = "no_area_attacks";

        /// <summary>Whether both belong to the same area, or neither to any.</summary>
        public static bool AreInOneArea(Spot one, Spot other) => AreaOf(one) == AreaOf(other);

        /// <summary>Whether what reaches all around does not reach who stands there.</summary>
        public static bool IsShelter(Spot spot) => spot.Block.Words.ContainsKey(SHELTER);

        // Null for none, which is another one than an area with an empty name.
        private static string AreaOf(Spot spot) => spot.Block.Words.TryGetValue(AREA, out string area) ? area : null;
    }
}
