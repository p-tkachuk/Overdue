using System;
using System.Globalization;

namespace Overdue.Settings
{
    /// <summary>Numbers as the game's texts have them, whatever the computer's language is.</summary>
    internal static class GameNumber
    {
        private const string WHOLE = "F0";
        private const string WITH_FRACTION = "F6";

        /// <summary>Reads the number that a text begins with. What follows it does not matter.</summary>
        /// <returns>0 when it begins with none.</returns>
        public static double Read(string text)
        {
            int at = text.Length > 0 && (text[0] == '-' || text[0] == '+') ? 1 : 0;
            int wholeEnd = SkipDigits(text, at);
            int digits = wholeEnd - at;
            int end = wholeEnd;
            if (wholeEnd < text.Length && text[wholeEnd] == '.')
            {
                end = SkipDigits(text, wholeEnd + 1);
                digits += end - wholeEnd - 1;
            }

            const NumberStyles STYLE = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
            return digits > 0
                && double.TryParse(text.AsSpan(0, end), STYLE, CultureInfo.InvariantCulture, out double number)
                    ? number
                    : 0;
        }

        /// <summary>Writes a whole number without a fraction and any other with six digits of it.</summary>
        public static string Write(double number)
        {
            // Without this, some versions of .NET write a zero below zero as such.
            if (number == 0)
            {
                return "0";
            }

            string format = number == Math.Truncate(number) ? WHOLE : WITH_FRACTION;
            return number.ToString(format, CultureInfo.InvariantCulture);
        }

        private static int SkipDigits(string text, int at)
        {
            while (at < text.Length && text[at] >= '0' && text[at] <= '9')
            {
                at++;
            }

            return at;
        }
    }
}
