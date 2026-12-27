using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>The colours of controls.</summary>
    internal static class ControlColors
    {
        /// <summary>That of a usual text.</summary>
        public static readonly Vector4 PLAIN = Vector4.One;

        // That of a text that stands out, and of one that stands out from a colour of its own.
        private static readonly Vector4 BRIGHT = new Vector4(1f, 0.85f, 0.4f, 1f);
        private static readonly Vector4 BRIGHT_BESIDE_OWN = Vector4.One;

        // What is left of the alpha of a faint text.
        private const float FAINT = 0.3f;

        /// <summary>A colour whose parts go up to 255.</summary>
        public static Vector4 Of(int red, int green, int blue, int alpha = byte.MaxValue) =>
            new Vector4(red, green, blue, alpha) / byte.MaxValue;

        /// <summary>The colour of a text of a control.</summary>
        /// <param name="own">The one that the control gives it; null for none.</param>
        public static Vector4 OfText(in Vector4? own, bool isBright, bool isFaint)
        {
            Vector4 color = own ?? PLAIN;
            if (isBright)
            {
                color = own.HasValue ? BRIGHT_BESIDE_OWN : BRIGHT;
            }

            color.W *= isFaint ? FAINT : 1f;
            return color;
        }
    }
}
