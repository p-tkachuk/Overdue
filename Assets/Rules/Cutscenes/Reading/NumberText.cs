using System;
using System.Globalization;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>
    /// Reads numbers from the start of a text, as far as it is a number. Spaces in front are passed over, and a text with
    /// no number is 0.
    /// </summary>
    internal static class NumberText
    {
        private const int OCTAL = 8;
        private const int DECIMAL = 10;
        private const int HEXADECIMAL = 16;

        private static readonly char[] BLANKS = { ' ', '\t' };

        /// <summary>A sign and the digits that follow.</summary>
        public static int Whole(string text)
        {
            int start = AfterBlanks(text);
            long number = Signed(text, start, Digits(text, AfterSign(text, start), DECIMAL));
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, number));
        }

        /// <summary>Digits of base 16, with or without 0x in front.</summary>
        public static long Hexadecimal(string text)
        {
            int start = AfterBlanks(text);
            return Digits(text, HasHexadecimalMark(text, start) ? start + 2 : start, HEXADECIMAL);
        }

        /// <summary>
        /// A whole number in base 16 after 0x, in base 8 after another leading 0, and else in base 10.
        /// </summary>
        public static long Code(string text)
        {
            int start = AfterBlanks(text);
            int digits = AfterSign(text, start);
            if (HasHexadecimalMark(text, digits))
            {
                return Signed(text, start, Digits(text, digits + 2, HEXADECIMAL));
            }

            bool isOctal = digits < text.Length && text[digits] == '0';
            return Signed(text, start, Digits(text, digits, isOctal ? OCTAL : DECIMAL));
        }

        /// <summary>The longest number at the start, with a fraction and an exponent if it has them.</summary>
        public static double Real(string text)
        {
            int start = AfterBlanks(text);
            int whole = AfterSign(text, start);
            int end = AfterDigits(text, whole);
            int digits = end - whole;
            if (end < text.Length && text[end] == '.')
            {
                int fraction = end + 1;
                end = AfterDigits(text, fraction);
                digits += end - fraction;
            }

            if (digits == 0)
            {
                return 0;
            }

            if (end < text.Length && (text[end] == 'e' || text[end] == 'E'))
            {
                int exponent = AfterSign(text, end + 1);
                int afterExponent = AfterDigits(text, exponent);
                end = afterExponent > exponent ? afterExponent : end;
            }

            double.TryParse(
                text.Substring(start, end - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number);
            return number;
        }

        /// <summary>Three numbers with spaces between them; missing ones are 0.</summary>
        public static Vector3 Vector(string text)
        {
            string[] parts = text.Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
            return new Vector3(Part(parts, 0), Part(parts, 1), Part(parts, 2));
        }

        private static float Part(string[] parts, int index) => index < parts.Length ? (float)Real(parts[index]) : 0f;

        private static int AfterBlanks(string text)
        {
            int index = 0;
            while (index < text.Length && Array.IndexOf(BLANKS, text[index]) >= 0)
            {
                index++;
            }

            return index;
        }

        private static int AfterSign(string text, int index) =>
            index < text.Length && (text[index] == '-' || text[index] == '+') ? index + 1 : index;

        private static int AfterDigits(string text, int index)
        {
            while (index < text.Length && DigitAt(text, index) < DECIMAL)
            {
                index++;
            }

            return index;
        }

        private static bool HasHexadecimalMark(string text, int index) =>
            index + 1 < text.Length && text[index] == '0' && (text[index + 1] == 'x' || text[index + 1] == 'X');

        private static long Signed(string text, int start, long number) =>
            start < text.Length && text[start] == '-' ? -number : number;

        /// <summary>The digits from an index on as a number; one that is too long stays at the largest.</summary>
        private static long Digits(string text, int index, int numberBase)
        {
            long number = 0;
            for (; index < text.Length; index++)
            {
                int digit = DigitAt(text, index);
                if (digit >= numberBase)
                {
                    break;
                }

                number = number > (long.MaxValue - digit) / numberBase ? long.MaxValue : number * numberBase + digit;
            }

            return number;
        }

        /// <summary>The value of a digit of any base up to 16; more than any digit for another character.</summary>
        private static int DigitAt(string text, int index)
        {
            char character = text[index];
            if (character >= '0' && character <= '9')
            {
                return character - '0';
            }

            char lower = char.ToLowerInvariant(character);
            return lower >= 'a' && lower <= 'f' ? lower - 'a' + DECIMAL : int.MaxValue;
        }
    }
}
