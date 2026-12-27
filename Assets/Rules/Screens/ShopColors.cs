using System.Numerics;

namespace Overdue.Screens
{
    /// <summary>The colours of the screen of a shop.</summary>
    internal static class ShopColors
    {
        /// <summary>The colours of a picture or a font as they are.</summary>
        public static readonly Vector4 WHITE = Vector4.One;

        public static readonly Vector4 BLACK = Of(0, 0, 0);

        /// <summary>Behind numbers, and for what is written on the mark.</summary>
        public static readonly Vector4 INK = Of(1, 1, 1);

        public static readonly Vector4 GREY = Of(48, 48, 48);
        public static readonly Vector4 CYAN = Of(0, 240, 255);

        /// <summary>The cyan of what is empty.</summary>
        public static readonly Vector4 DARK = Of(0, 80, 96);

        public static readonly Vector4 GREEN = Of(0, 160, 0);
        public static readonly Vector4 RED = Of(160, 0, 0);
        public static readonly Vector4 YELLOW = Of(255, 255, 0);

        private static Vector4 Of(float red, float green, float blue) =>
            new Vector4(red / byte.MaxValue, green / byte.MaxValue, blue / byte.MaxValue, 1f);
    }
}
