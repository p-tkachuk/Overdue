using System.Numerics;

namespace Overdue.Menus
{
    /// <summary>The colours of the page.</summary>
    internal static class ModColors
    {
        /// <summary>That of rows, and of what stands over the name of something.</summary>
        public static readonly Vector4 CYAN = Of(0f, 240f, 255f);

        /// <summary>What lies under the chosen row of a list.</summary>
        public static readonly Vector4 CHOSEN = Of(0f, 88f, 95f);

        /// <summary>What lies under a head.</summary>
        public static readonly Vector4 HEAD = Of(48f, 48f, 48f);

        // Each by itself, so that the alpha is exactly 1.
        private static Vector4 Of(float red, float green, float blue) =>
            new Vector4(red / byte.MaxValue, green / byte.MaxValue, blue / byte.MaxValue, 1f);
    }
}
