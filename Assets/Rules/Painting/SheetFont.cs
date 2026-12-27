using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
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

        public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color)
        {
            int before = 0;
            for (int at = 0; at < text.Length; at++)
            {
                int letterWidth = sheet.WidthOf(text[at]);
                if (before + letterWidth >= width)
                {
                    return at;
                }

                if (to != null)
                {
                    sheet.Paint(to, text[at], x + before, y, color);
                }

                before += letterWidth + GAP;
            }

            return text.Length;
        }

        public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color)
        {
            var middle = new MiddleText(sheet, text, width);
            middle.Write(to, x, y + (height - middle.CountLines() * Height) / 2, color);
        }

        public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
            new TextFlow(sheet, to, text, room, color, shown).Write();
    }
}
