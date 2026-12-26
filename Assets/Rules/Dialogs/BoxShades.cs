using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>The colours of the box behind a window, one for each corner.</summary>
    internal static class BoxShades
    {
        private const int BITS_OF_BYTE = 8;
        private const uint BYTE = 255;

        // From the upper left corner round to the lower left, in the numbers of a file: alpha, blue, green, red.
        private static readonly uint[] USUAL = { 0xBAD13328, 0x7C562B19, 0x8E4C0000, 0x89000000 };

        /// <param name="colors">As the window's file has them, 0 for the usual one; null for none.</param>
        public static Cutout Paint(Vector2 from, Vector2 size, IReadOnlyList<uint> colors)
        {
            Vector2 to = from + size;
            return new Cutout(
                null, new CutoutCorner(from, ColorOf(colors, 0)),
                new CutoutCorner(new Vector2(to.X, from.Y), ColorOf(colors, 1)),
                new CutoutCorner(to, ColorOf(colors, 2)),
                new CutoutCorner(new Vector2(from.X, to.Y), ColorOf(colors, 3)), Vector2.Zero, Vector2.Zero);
        }

        private static Vector4 ColorOf(IReadOnlyList<uint> colors, int corner)
        {
            uint color = colors != null && corner < colors.Count ? colors[corner] : 0;
            color = color == 0 ? USUAL[corner] : color;
            return new Vector4(ShareOf(color, 0), ShareOf(color, 1), ShareOf(color, 2), ShareOf(color, 3));
        }

        // One of the four bytes, the lowest first, from 0 to 1.
        private static float ShareOf(uint color, int place) => ((color >> (place * BITS_OF_BYTE)) & BYTE) / (float)BYTE;
    }
}
