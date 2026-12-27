using System.Collections.Generic;

namespace Overdue.Painting
{
    /// <summary>
    /// Breaks a text into the lines of a box. The rules are the game's, slips included: windows break theirs otherwise.
    /// </summary>
    internal sealed class LineBreaker
    {
        private const int BLANK_WIDTH = 7;
        private const char SPACE = ' ';
        private const char TAB = '\t';
        private const char LINE_BREAK = '\n';
        private const char CARRIAGE_RETURN = '\r';

        // What lines hang under, and how far behind it they begin.
        private const char BULLET = '|';
        private const char OTHER_BULLET = '@';
        private const int BEHIND_BULLET = 2;

        private readonly string text;
        private readonly int room;

        // How far the text goes before each of its letters.
        private readonly int[] places;

        private LineBreaker(string text, IFont font, int room)
        {
            this.text = text;
            this.room = room;
            places = PlacesOf(text, font);
        }

        /// <summary>Adds the lines of a text below those of a box.</summary>
        /// <param name="font">Null when there is none: then letters take no room.</param>
        public static void Break(string text, IFont font, TextBox box)
        {
            if (!string.IsNullOrEmpty(text))
            {
                new LineBreaker(text, font, box.Width - box.Margin).Break(box.Lines, box.HasHangingLines);
            }
        }

        private void Break(List<string> to, bool isHanging)
        {
            int indent = 0;
            int start = 0;
            while (start < text.Length)
            {
                int end = text.IndexOf(LINE_BREAK, start);
                if (!TryFit(start, end < 0 ? text.Length : end, 0, out end))
                {
                    // Too wide a word: it is tried again with a letter less, below an empty line.
                    to.Add(string.Empty);
                    start++;
                    continue;
                }

                int bullet = isHanging ? FindBullet(start, end) : -1;
                if (bullet >= 0)
                {
                    indent = bullet - start + BEHIND_BULLET;
                    to.Add(Line(start, end));
                }
                else if (TryFit(start, end, indent, out int hangingEnd))
                {
                    end = hangingEnd;
                    to.Add(new string(SPACE, indent) + Line(start, end));
                }
                else
                {
                    // Not even a word has room behind the spaces. Without them it has.
                    to.Add(Line(start, end));
                }

                start = end + 1;
            }
        }

        /// <summary>Finds how much of a stretch goes into a line: all of it, or up to a blank.</summary>
        /// <param name="indent">The number of spaces before it.</param>
        /// <param name="lineEnd">Where the line ends. The blank there is dropped, as a line break is.</param>
        /// <returns>False when there is no blank up to which it fits.</returns>
        private bool TryFit(int start, int end, int indent, out int lineEnd)
        {
            lineEnd = end;
            if (start == end || Fits(start, end, indent))
            {
                return true;
            }

            // Those that fit are all before those that do not. It has to fit with the blank itself.
            lineEnd = -1;
            for (int at = start; at < end && Fits(start, at + 1, indent); at++)
            {
                lineEnd = IsBlank(text[at]) ? at : lineEnd;
            }

            return lineEnd >= 0;
        }

        private bool Fits(int start, int end, int indent) =>
            indent * BLANK_WIDTH + places[end] - places[start] < room;

        // -1 when there is none.
        private int FindBullet(int start, int end)
        {
            for (int at = start; at < end; at++)
            {
                if (text[at] == BULLET || text[at] == OTHER_BULLET)
                {
                    return at;
                }
            }

            return -1;
        }

        private string Line(int start, int end) =>
            text.Substring(start, end - start).Replace(CARRIAGE_RETURN.ToString(), string.Empty);

        private static int[] PlacesOf(string text, IFont font)
        {
            var widths = new Dictionary<char, int>();
            var places = new int[text.Length + 1];
            for (int at = 0; at < text.Length; at++)
            {
                char letter = text[at];
                if (!widths.TryGetValue(letter, out int width))
                {
                    width = IsBlank(letter) ? BLANK_WIDTH : font?.Width(letter.ToString()) ?? 0;
                    widths.Add(letter, width);
                }

                places[at + 1] = places[at] + width;
            }

            return places;
        }

        private static bool IsBlank(char letter) => letter == SPACE || letter == TAB;
    }
}
