using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>The colours of controls.</summary>
    internal static class ControlColors
    {
        /// <summary>That of a usual text.</summary>
        public static readonly Vector4 PLAIN = Vector4.One;

        public static readonly Vector4 FAINT = new Vector4(1f, 1f, 1f, 0.3f);

        public static readonly Vector4 BRIGHT = new Vector4(1f, 0.85f, 0.4f, 1f);

        /// <summary>A colour whose parts go up to 255.</summary>
        public static Vector4 Of(int red, int green, int blue, int alpha) =>
            new Vector4(red, green, blue, alpha) / byte.MaxValue;
    }
}
