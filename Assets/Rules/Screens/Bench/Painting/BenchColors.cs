using System.Numerics;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The colours of the bench: of its texts and seats, of the kinds of bugs and of the nodes.</summary>
    internal static class BenchColors
    {
        public static readonly Vector4 BLACK = Of(1f, 1f, 1f);
        public static readonly Vector4 NEARLY_BLACK = new Vector4(0.01f, 0.01f, 0.01f, 1f);
        public static readonly Vector4 DARK = Of(48f, 48f, 48f);
        public static readonly Vector4 GREY = Of(160f, 160f, 160f);
        public static readonly Vector4 LIGHT = Of(192f, 192f, 192f);
        public static readonly Vector4 WHITE = Vector4.One;
        public static readonly Vector4 CYAN = Of(0f, 240f, 255f);
        public static readonly Vector4 RED = Of(255f, 0f, 0f);

        /// <summary>For a seat of which nobody knows yet which one it is to be.</summary>
        public static readonly Vector4 NO_SEAT = Of(96f, 96f, 96f);

        private const float FULL = 255f;

        private static readonly Vector4 YELLOW = Of(255f, 255f, 0f);
        private static readonly Vector4 GREEN = Of(0f, 255f, 0f);
        private static readonly Vector4 DARK_CYAN = Of(0f, 192f, 192f);
        private static readonly Vector4 BLUE = Of(64f, 64f, 255f);
        private static readonly Vector4 PURPLE = Of(255f, 64f, 255f);
        private static readonly Vector4 DARK_GREY = Of(80f, 80f, 80f);
        private static readonly Vector4 DARK_BLUE = Of(40f, 45f, 128f);

        /// <summary>The colour of a kind of bugs. There are none of the kinds that have none.</summary>
        public static Vector4 OfKind(int kind) => kind switch
        {
            0 => RED,
            1 => YELLOW,
            2 => GREEN,
            3 => DARK_CYAN,
            4 => BLUE,
            5 => PURPLE,
            6 => LIGHT,
            7 => DARK_GREY,
            Bug.WILD => DARK_BLUE,
            _ => WHITE,
        };

        public static Vector4 OfNode(int node) => node switch
        {
            1 => RED,
            2 => YELLOW,
            3 => GREEN,
            4 => DARK_CYAN,
            5 => BLUE,
            6 => PURPLE,
            _ => WHITE,
        };

        /// <summary>A colour with another alpha.</summary>
        public static Vector4 With(in Vector4 color, float alpha) => new Vector4(color.X, color.Y, color.Z, alpha);

        // Up to 255.
        private static Vector4 Of(float red, float green, float blue) => new Vector4(red, green, blue, FULL) / FULL;
    }
}
