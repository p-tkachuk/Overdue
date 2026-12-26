using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Writes one text into a room, broken into lines.</summary>
    internal sealed class TextFlow
    {
        private const char SPACE = ' ';
        private const char TAB = '\t';
        private const char LINE_BREAK = '\n';

        private readonly FontSheet sheet;
        private readonly List<Cutout> to;
        private readonly string text;
        private readonly TextRoom room;
        private readonly Vector4 color;
        private readonly int shown;

        // Where the next letter goes.
        private int x;
        private int y;

        /// <param name="to">Null to write nothing.</param>
        /// <param name="shown">How many characters from the start are seen.</param>
        public TextFlow(FontSheet sheet, List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown)
        {
            this.sheet = sheet;
            this.to = to;
            this.text = text;
            this.room = room;
            this.color = color;
            this.shown = shown;
            x = room.X;
            y = room.Y;
        }

        // Whether the line that has begun would stand too low. The text ends then.
        private bool IsTooLow => y > room.Last;

        /// <returns>The top of the line that would follow.</returns>
        public int Write()
        {
            int at = 0;
            while (at < text.Length && !IsTooLow)
            {
                int end = EndOfWord(at);
                WriteWord(at, end);
                if (IsTooLow)
                {
                    break;
                }

                if (end == text.Length || text[end] == LINE_BREAK)
                {
                    BeginLine();
                }
                else if (text[end] == SPACE)
                {
                    x += sheet.WidthOf(SPACE);
                }

                at = end + 1;
            }

            return y;
        }

        private static bool IsBetweenWords(char letter) => letter == SPACE || letter == TAB || letter == LINE_BREAK;

        private int EndOfWord(int at)
        {
            while (at < text.Length && !IsBetweenWords(text[at]))
            {
                at++;
            }

            return at;
        }

        // The word can be without letters, as between two spaces. It takes its place all the same.
        private void WriteWord(int at, int end)
        {
            int width = 0;
            for (int letter = at; letter < end; letter++)
            {
                width += Step(letter);
            }

            while (x + width >= room.Right)
            {
                // One that is too wide for any line fills up this one. Else it is left for the next one whole.
                if (room.Left + width >= room.Right)
                {
                    bool takesOne = x == room.Left;
                    while (at < end && (takesOne || x + sheet.WidthOf(text[at]) < room.Right))
                    {
                        width -= Step(at);
                        WriteLetter(at++);
                        takesOne = false;
                    }

                    if (at == end)
                    {
                        return;
                    }
                }

                BeginLine();
                if (IsTooLow)
                {
                    return;
                }
            }

            while (at < end)
            {
                WriteLetter(at++);
            }
        }

        private int Step(int at) => sheet.WidthOf(text[at]) + SheetFont.GAP;

        private void WriteLetter(int at)
        {
            if (to != null && at < shown)
            {
                sheet.Paint(to, text[at], x, y, color);
            }

            x += Step(at);
        }

        private void BeginLine()
        {
            x = room.Left;
            y += sheet.Height + SheetFont.GAP;
        }
    }
}
