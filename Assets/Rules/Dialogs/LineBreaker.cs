using System.Collections.Generic;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Breaks a text into the lines of a box. The rules are the game's, slips included: windows break theirs otherwise.
    /// </summary>
    internal sealed class LineBreaker
    {
        // What of a box has no room for letters: its rims and the scroll bar.
        private const int MARGIN = 30;

        private const int BLANK_WIDTH = 7;
        private const char LINE_BREAK = '\n';
        private const char CARRIAGE_RETURN = '\r';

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

        /// <param name="font">Null when there is none: then letters take no room.</param>
        /// <param name="width">That of the box.</param>
        /// <param name="to">Gets the lines.</param>
        public static void Break(string text, IFont font, int width, List<string> to)
        {
            if (!string.IsNullOrEmpty(text))
            {
                new LineBreaker(text, font, width - MARGIN).Break(to);
            }
        }

        private void Break(List<string> to)
        {
            int start = 0;
            while (start < text.Length)
            {
                int end = text.IndexOf(LINE_BREAK, start);
                end = end < 0 ? text.Length : end;
                if (start == end || Fits(start, end))
                {
                    to.Add(Line(start, end));
                    start = end + 1;
                    continue;
                }

                int blank = LastBlankThatFits(start, end);
                if (blank >= 0)
                {
                    to.Add(Line(start, blank));
                    start = blank + 1;
                }
                else
                {
                    // Too wide a word: it is tried again with a letter less, below an empty line.
                    to.Add(string.Empty);
                    start++;
                }
            }
        }

        private bool Fits(int start, int end) => places[end] - places[start] < room;

        // -1 when there is none. Those that fit are all before those that do not.
        private int LastBlankThatFits(int start, int end)
        {
            int last = -1;
            for (int at = start; at < end && Fits(start, at + 1); at++)
            {
                last = IsBlank(text[at]) ? at : last;
            }

            return last;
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

        private static bool IsBlank(char letter) => letter == ' ' || letter == '\t';
    }
}
