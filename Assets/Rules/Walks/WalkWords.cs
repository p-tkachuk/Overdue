using System;
using System.Numerics;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>What the map writes about an entity, as far as walking goes.</summary>
    internal static class WalkWords
    {
        public const string CLASS = "classname";
        public const string NAME = "targetname";
        public const string TARGET = "target";
        public const string SEQUENCE = "sequence";

        private static readonly char[] BETWEEN = { ' ', '\t' };

        /// <summary>A word; empty when there is none.</summary>
        public static string Text(Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string text) && text != null
                ? text
                : string.Empty;

        /// <summary>The number that a word begins with; 0 without the word, and for one that is no number.</summary>
        public static double Number(Entity entity, string key)
        {
            double number = LeadingNumber.Of(Text(entity, key));
            return double.IsNaN(number) ? 0.0 : number;
        }

        /// <summary>The three numbers of a word, with spaces between them; 0 for each that is not there.</summary>
        public static Vector3 Place(Entity entity, string key)
        {
            string[] numbers = Text(entity, key).Split(BETWEEN, StringSplitOptions.RemoveEmptyEntries);
            float At(int index) => index < numbers.Length ? (float)LeadingNumber.Of(numbers[index]) : 0f;
            return new Vector3(At(0), At(1), At(2));
        }

        public static bool IsA(Entity entity, string className) =>
            string.Equals(Text(entity, CLASS), className, StringComparison.OrdinalIgnoreCase);
    }
}
