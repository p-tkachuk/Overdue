using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Reads what words say, and writes numbers into them.</summary>
    internal static class Words
    {
        private const char BLANK = ' ';
        private const char BEFORE_BODY = '*';

        // As many places as a number can need here, but no exponent, which nobody would read.
        private const string PLAIN = "0.##############################";

        /// <summary>The word of a key; empty when there is none.</summary>
        public static string Find(this IReadOnlyDictionary<string, string> words, string key) =>
            words.TryGetValue(key, out string text) ? text : string.Empty;

        /// <summary>A copy of words that can be changed, by keys in any case.</summary>
        public static Dictionary<string, string> Copy(this IReadOnlyDictionary<string, string> words)
        {
            var copy = new Dictionary<string, string>(words.Count, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> word in words)
            {
                copy[word.Key] = word.Value;
            }

            return copy;
        }

        /// <summary>The number that a word begins with; 0 for none, and without the word.</summary>
        public static double Number(this IReadOnlyDictionary<string, string> words, string key) =>
            LeadingNumber.Of(words.Find(key));

        /// <summary>The same, but another one instead of 0.</summary>
        public static float Number(this IReadOnlyDictionary<string, string> words, string key, float usual)
        {
            double number = words.Number(key);
            return number != 0 ? (float)number : usual;
        }

        /// <summary>The whole number that a word begins with; 0 for none, and without the word.</summary>
        public static int Whole(this IReadOnlyDictionary<string, string> words, string key) => Whole(words.Find(key));

        /// <summary>The whole number that a word begins with; 0 for none.</summary>
        public static int Whole(string text) => CutOff(LeadingNumber.Of(text));

        /// <summary>A number without what stands behind its point. One that is too large becomes the largest.</summary>
        public static int CutOff(double number) => (int)Math.Clamp(number, int.MinValue, int.MaxValue);

        /// <summary>The three numbers of a word with blanks between them; 0 for each that is missing.</summary>
        public static Vector3 Three(this IReadOnlyDictionary<string, string> words, string key) =>
            Three(words.Find(key));

        /// <summary>Three numbers with blanks between them; 0 for each that is missing.</summary>
        public static Vector3 Three(string text)
        {
            string[] parts = text.Split(BLANK, StringSplitOptions.RemoveEmptyEntries);
            float Part(int index) => index < parts.Length ? (float)LeadingNumber.Of(parts[index]) : 0f;
            return new Vector3(Part(0), Part(1), Part(2));
        }

        /// <summary>Whether a word "model" names a body of the map, whether the map has it or not.</summary>
        public static bool IsBody(string model) => model.Length > 0 && model[0] == BEFORE_BODY;

        /// <summary>The number of the body that a word "model" names; 0 for none.</summary>
        /// <param name="count">How many bodies the map has.</param>
        public static int Body(string model, int count) =>
            IsBody(model) && int.TryParse(
                model.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out int body) && body < count
                ? body : 0;

        /// <summary>The word "model" that names a body.</summary>
        public static string OfBody(int body) => BEFORE_BODY + body.ToString(CultureInfo.InvariantCulture);

        /// <summary>Writes a number so that reading it gives the same one again.</summary>
        public static string Write(float number) => ((double)number).ToString(PLAIN, CultureInfo.InvariantCulture);

        public static string Write(Vector3 three) =>
            string.Join(BLANK.ToString(), Write(three.X), Write(three.Y), Write(three.Z));
    }
}
