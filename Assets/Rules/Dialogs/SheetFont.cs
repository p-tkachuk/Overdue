using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Writes texts with the letters of a font's picture.</summary>
    internal sealed class SheetFont : IFont
    {
        /// <summary>What lies between two letters, and between two lines.</summary>
        public const int GAP = 1;

        private readonly FontSheet sheet;

        public SheetFont(FontSheet sheet)
        {
            this.sheet = sheet;
        }

        public int Height => sheet.Height;

        public int Width(string text)
        {
            int width = 0;
            foreach (char letter in text)
            {
                width += sheet.WidthOf(letter) + GAP;
            }

            return width;
        }

        public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
        {
            int at = x;
            foreach (char letter in text)
            {
                sheet.Paint(to, letter, at, y, color);
                at += sheet.WidthOf(letter) + GAP;
            }

            return at - x;
        }

        public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
            new TextFlow(sheet, to, text, room, color, shown).Write();
    }
}
