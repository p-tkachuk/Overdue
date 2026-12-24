using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>The settings of a moving picture's file, or of one block in it, by their keys.</summary>
    internal sealed class Settings
    {
        private const NumberStyles NUMBER = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

        private readonly Dictionary<string, string> values = new Dictionary<string, string>();

        /// <summary>Of a setting that is there twice, the last one counts.</summary>
        public void Set(string key, string value) => values[key] = value;

        /// <exception cref="InvalidDataException">It is left out.</exception>
        public string Word(string key) =>
            values.TryGetValue(key, out string value) ? value : throw new InvalidDataException($"There is no {key}.");

        /// <param name="usual">What counts when it is left out.</param>
        public string Word(string key, string usual) => values.TryGetValue(key, out string value) ? value : usual;

        /// <param name="usual">What counts when it is left out.</param>
        /// <exception cref="InvalidDataException">It is no number.</exception>
        public double Number(string key, double usual) => values.ContainsKey(key) ? Number(key) : usual;

        /// <param name="usual">What counts when it is left out.</param>
        /// <exception cref="InvalidDataException">It is no number.</exception>
        public int Whole(string key, int usual) => values.ContainsKey(key) ? Whole(key) : usual;

        /// <summary>A whole number. A fraction is cut off.</summary>
        /// <exception cref="InvalidDataException">It is left out, or is no number.</exception>
        public int Whole(string key)
        {
            double number = Number(key);
            FormatGuard.Require(number >= int.MinValue && number <= int.MaxValue, $"{key} is too large.");
            return (int)number;
        }

        /// <summary>Yes or no, written as 1 or 0.</summary>
        /// <param name="usual">What counts when it is left out.</param>
        /// <exception cref="InvalidDataException">It is no number.</exception>
        public bool Is(string key, bool usual) => values.ContainsKey(key) ? Number(key) != 0 : usual;

        private double Number(string key)
        {
            string word = Word(key);
            bool isNumber = double.TryParse(word, NUMBER, CultureInfo.InvariantCulture, out double number);
            FormatGuard.Require(isNumber && double.IsFinite(number), $"{key} is no number: {word}");
            return number;
        }
    }
}
