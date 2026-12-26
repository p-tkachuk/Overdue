using System;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The words by which somebody is found and made.</summary>
    internal static class EntityWords
    {
        public const string CLASS = "classname";
        public const string TARGET = "targetname";
        public const string SEQUENCE = "sequence";
        public const string SCALING = "newscaling";

        /// <summary>With this the class of one of the party's characters begins; his name comes behind it.</summary>
        public const string MEMBER = "character_";

        /// <summary>Whether a word of his says this. One that he does not have says nothing.</summary>
        public static bool Says(
            this Entity who, string key, string value,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase) =>
            who.Words != null && who.Words.TryGetValue(key, out string word) && string.Equals(word, value, comparison);
    }
}
