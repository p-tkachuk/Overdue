using System;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Skills
{
    /// <summary>Reads what the map writes about an entity.</summary>
    internal static class EntityWords
    {
        /// <summary>Empty for a word that it does not have.</summary>
        public static string Word(this Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string value) ? value : string.Empty;

        /// <summary>Null for a word that it does not have.</summary>
        public static string WordOrNull(this Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string value) ? value : null;

        /// <summary>0 for a word that it does not have.</summary>
        public static double Number(this Entity entity, string key) => LeadingNumber.Of(entity.Word(key));

        /// <summary>Whether a word is this name, in any case. An empty name is nobody's.</summary>
        public static bool IsNamed(this Entity entity, string key, string name) =>
            name.Length > 0 && entity.Word(key).Equals(name, StringComparison.OrdinalIgnoreCase);
    }
}
