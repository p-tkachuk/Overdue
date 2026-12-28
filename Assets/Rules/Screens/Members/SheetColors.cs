using System.Numerics;
using Overdue.Painting;

namespace Overdue.Screens
{
    /// <summary>The colours of what is shown of a member.</summary>
    internal static class SheetColors
    {
        private const float FULL = 255f;

        public static readonly Vector4 BLACK = Of(1f, 1f, 1f);
        public static readonly Vector4 WHITE = Of(255f, 255f, 255f);
        public static readonly Vector4 GREY = Of(160f, 160f, 160f);
        public static readonly Vector4 DULL = Of(128f, 128f, 128f);

        /// <summary>For one who is not in the party, and for a place where nobody is.</summary>
        public static readonly Vector4 AWAY = Of(121f, 121f, 121f), NOBODY = new Vector4(AWAY.X, AWAY.Y, AWAY.Z, 0.3f);

        /// <summary>For NRG, and for NRG that does not pay for the shields.</summary>
        public static readonly BarShade GREEN = new BarShade(Of(0f, 48f, 0f), Of(0f, 160f, 0f), Of(0f, 255f, 0f));
        public static readonly BarShade RED = new BarShade(Of(48f, 0f, 0f), Of(160f, 0f, 0f), Of(255f, 0f, 0f));

        /// <summary>For shields.</summary>
        public static readonly BarShade DARK_GREEN = new BarShade(Of(0f, 32f, 0f), Of(0f, 64f, 0f), Of(0f, 160f, 0f));

        /// <summary>For the bars of a place where nobody is.</summary>
        public static readonly BarShade NONE = new BarShade(Of(0f, 0f, 0f), Of(0f, 0f, 0f), Of(0f, 0f, 0f));

        /// <param name="red">Up to 255, as the others.</param>
        public static Vector4 Of(float red, float green, float blue) => new Vector4(red, green, blue, FULL) / FULL;
    }
}
