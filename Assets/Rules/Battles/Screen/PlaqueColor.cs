using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>The colours of what lies over a battle, all opaque.</summary>
    internal static class PlaqueColor
    {
        public static readonly Vector4 BLACK = Of(0x000000);
        public static readonly Vector4 WHITE = Of(0xFFFFFF);
        public static readonly Vector4 YELLOW = Of(0xFFFF00);
        public static readonly Vector4 GREEN = Of(0x00FF00);
        public static readonly Vector4 RED = Of(0xFF0000);

        private const int BITS_OF_PART = 8;

        /// <param name="rgb">Red, green and blue, a byte for each.</param>
        public static Vector4 Of(int rgb) => new Vector4(
            Part(rgb >> (2 * BITS_OF_PART)), Part(rgb >> BITS_OF_PART), Part(rgb), 1f);

        private static float Part(int bits) => (bits & byte.MaxValue) / (float)byte.MaxValue;
    }
}
