using System;
using System.Text;

namespace Overdue.Dialogs
{
    /// <summary>With what the places of a text are filled, one after the other.</summary>
    internal interface IPlaceValues
    {
        int Count { get; }

        double Number(int index);

        string Text(int index);
    }

    /// <summary>Fills the places in a text, such as "%d", as C does it.</summary>
    internal static class Places
    {
        private const char PLACE = '%';
        private const char POINT = '.';
        private const char ZERO = '0';
        private const int TEN = 10;

        // Digits behind the point when the place does not say how many.
        private const int USUAL_DIGITS = 6;

        // No text is wider. It keeps a slip in a file from filling the memory.
        private const int WIDEST = 1000;

        /// <summary>The text filled. Without anything to fill it with it stays as it is.</summary>
        public static string Fill(string text, IPlaceValues values) => values.Count == 0 ? text : FillAll(text, values);

        /// <summary>The same, but two signs become one also when there is nothing to fill it with.</summary>
        public static string FillAll(string text, IPlaceValues values)
        {
            int place = text.IndexOf(PLACE);
            if (place < 0)
            {
                return text;
            }

            var filled = new StringBuilder();
            int at = 0;
            int next = 0;
            for (; place >= 0; place = text.IndexOf(PLACE, at))
            {
                filled.Append(text, at, place - at);
                at = place + 1;
                if (at < text.Length && text[at] == PLACE)
                {
                    filled.Append(PLACE);
                    at++;
                }
                else if (Format.TryRead(text, at, out Format format) && next < values.Count)
                {
                    filled.Append(format.Write(values, next++));
                    at = format.End;
                }
                else
                {
                    filled.Append(PLACE);
                }
            }

            return filled.Append(text, at, text.Length - at).ToString();
        }

        /// <summary>What a place says of how it is filled.</summary>
        private readonly struct Format
        {
            private readonly char letter;
            private readonly bool hasZeros;
            private readonly int width;
            private readonly int? precision;

            private Format(char letter, bool hasZeros, int width, int? precision, int end)
            {
                this.letter = letter;
                this.hasZeros = hasZeros;
                this.width = width;
                this.precision = precision;
                End = end;
            }

            /// <summary>Where the text goes on.</summary>
            public int End { get; }

            /// <param name="at">Right behind the sign.</param>
            /// <returns>False when it is no place.</returns>
            public static bool TryRead(string text, int at, out Format format)
            {
                bool hasZeros = at < text.Length && text[at] == ZERO;
                int width = Digits(text, ref at);
                int? precision = null;
                if (at < text.Length && text[at] == POINT)
                {
                    at++;
                    precision = Digits(text, ref at);
                }

                char letter = at < text.Length ? text[at] : default;
                format = new Format(letter, hasZeros, width, precision, at + 1);
                return letter == 'd' || letter == 'i' || letter == 'f' || letter == 's';
            }

            public string Write(IPlaceValues values, int index)
            {
                switch (letter)
                {
                    case 's':
                        string text = values.Text(index);
                        return text.Substring(0, Math.Min(precision ?? text.Length, text.Length)).PadLeft(width);
                    case 'f':
                        return Widen(FixedPoint.Write(values.Number(index), precision ?? USUAL_DIGITS), hasZeros);
                    default:
                        return Widen(WriteWhole(Whole.Of(values.Number(index))), hasZeros && precision == null);
                }
            }

            private static int Digits(string text, ref int at)
            {
                int number = 0;
                for (; at < text.Length && text[at] >= ZERO && text[at] <= '9'; at++)
                {
                    number = Math.Min(number * TEN + text[at] - ZERO, WIDEST);
                }

                return number;
            }

            // The precision is how many digits there are at least.
            private string WriteWhole(int number)
            {
                string digits = Whole.Write(number);
                return number < 0
                    ? "-" + digits.Substring(1).PadLeft(precision ?? 0, ZERO) : digits.PadLeft(precision ?? 0, ZERO);
            }

            // Zeros come behind the sign, blanks before it.
            private string Widen(string number, bool byZeros)
            {
                if (!byZeros)
                {
                    return number.PadLeft(width);
                }

                return number[0] == '-'
                    ? "-" + number.Substring(1).PadLeft(width - 1, ZERO) : number.PadLeft(width, ZERO);
            }
        }
    }
}
