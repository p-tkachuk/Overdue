using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Overdue.Files
{
    /// <summary>
    /// Puts values into a text's places, which are written as %s, %d, %i, and with a least length as %02d.
    /// </summary>
    internal static class TextPlaces
    {
        private const char BEGIN = '%';
        private const string KINDS = "sdi";
        private const char ZERO = '0';
        private const char NINE = '9';
        private const int BASE = 10;

        /// <summary>The most that a place can ask for. The number in a text can be as long as it likes.</summary>
        private const int MOST_LETTERS = 1000;

        public static string Fill(string text, object[] values)
        {
            var filled = new StringBuilder(text.Length);
            int taken = 0;
            int index = 0;
            while (index < text.Length)
            {
                if (!TryReadPlace(text, index, out Place place))
                {
                    filled.Append(text[index]);
                    index++;
                    continue;
                }

                // A place without a value is empty, whatever its least length.
                if (taken < values.Length)
                {
                    string value = TextOf(values[taken]);
                    filled.Append(place.Filler, Math.Max(0, place.FewestLetters - value.Length)).Append(value);
                    taken++;
                }

                index = place.End;
            }

            return filled.ToString();
        }

        /// <summary>The values one after the other, for a reader who has to find out what they belong to.</summary>
        public static string Listed(object[] values) => string.Join(", ", values.Select(TextOf));

        /// <summary>A value as it is written in every country.</summary>
        private static string TextOf(object value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

        private static bool TryReadPlace(string text, int begin, out Place place)
        {
            place = default;
            if (text[begin] != BEGIN)
            {
                return false;
            }

            int fewest = 0;
            int index = begin + 1;
            while (index < text.Length && text[index] >= ZERO && text[index] <= NINE)
            {
                fewest = Math.Min(MOST_LETTERS, fewest * BASE + (text[index] - ZERO));
                index++;
            }

            if (index == text.Length || KINDS.IndexOf(text[index]) < 0)
            {
                return false;
            }

            place = new Place(index + 1, fewest, text[begin + 1] == ZERO ? ZERO : ' ');
            return true;
        }

        private readonly struct Place
        {
            public Place(int end, int fewestLetters, char filler)
            {
                End = end;
                FewestLetters = fewestLetters;
                Filler = filler;
            }

            /// <summary>Where the text goes on behind it.</summary>
            public int End { get; }

            public int FewestLetters { get; }

            /// <summary>What stands in front of a value that is too short.</summary>
            public char Filler { get; }
        }
    }
}
