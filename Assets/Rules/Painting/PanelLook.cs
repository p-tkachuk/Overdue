using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>What bars of figures, frames and columns have in common.</summary>
    internal static class PanelLook
    {
        public const string FOLDER = "graphics/interface/fatstat/";

        /// <summary>The font of figures, and of what stands out.</summary>
        public const string THIN_FONT = "_anoxthin";

        /// <summary>The colour of the same.</summary>
        public static readonly Vector4 TEXT_COLOR = ControlColors.Of(0, 240, 255);

        private const string FRAME = FOLDER + "fs_border.tga";
        private const string LIT_FRAME = FOLDER + "fs_borderhi.tga";
        private const string THICK_FRAME = FOLDER + "fs_borderthk.tga";
        private const string LIT_THICK_FRAME = FOLDER + "fs_borderthkhi.tga";

        /// <summary>The path of the picture of a frame.</summary>
        public static string FrameOf(bool isLit, bool isThick = false)
        {
            if (isThick)
            {
                return isLit ? LIT_THICK_FRAME : THICK_FRAME;
            }

            return isLit ? LIT_FRAME : FRAME;
        }

        /// <summary>A colour with a share of its alpha.</summary>
        public static Vector4 Faded(in Vector4 color, float share)
        {
            Vector4 faded = color;
            faded.W *= share;
            return faded;
        }
    }
}
