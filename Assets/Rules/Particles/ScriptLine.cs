using System;
using System.Globalization;
using System.Linq;

namespace Overdue.Particles
{
    /// <summary>A line of a script: a word, and what belongs to it.</summary>
    internal readonly struct ScriptLine
    {
        private const char SEPARATOR = ':';
        private const string HEXADECIMAL = "0x";

        private readonly string[] fields;

        public ScriptLine(string text)
        {
            fields = text.Split(SEPARATOR).Select(field => field.Trim()).ToArray();
        }

        public string Word => fields[0];

        /// <summary>The first text behind the word; null when there is none.</summary>
        public string Text => fields.Length > 1 ? fields[1] : null;

        /// <summary>Reads some of its fields as numbers.</summary>
        /// <param name="first">The first of them, the word being 0.</param>
        /// <param name="count">How many there have to be.</param>
        /// <param name="more">How many more there may be; those that are not there are 0.</param>
        /// <returns>False when one is missing, or is no number.</returns>
        public bool TryReadNumbers(int first, int count, int more, out double[] numbers)
        {
            numbers = new double[count + more];
            for (int index = 0; index < numbers.Length; index++)
            {
                int at = first + index;
                bool canBeLeftOut = index >= count;
                if (canBeLeftOut && (at >= fields.Length || fields[at].Length == 0))
                {
                    continue;
                }

                if (at >= fields.Length || !TryReadNumber(fields[at], out numbers[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryReadNumber(string text, out double number)
        {
            if (text.StartsWith(HEXADECIMAL, StringComparison.OrdinalIgnoreCase))
            {
                bool isWhole = uint.TryParse(
                    text.Substring(HEXADECIMAL.Length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture,
                    out uint whole);
                number = whole;
                return isWhole;
            }

            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                && !double.IsNaN(number) && !double.IsInfinity(number);
        }
    }
}
