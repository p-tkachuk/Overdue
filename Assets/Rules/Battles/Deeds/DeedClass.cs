using System;

namespace Overdue.Battles
{
    /// <summary>The class of somebody's body, by which the scripts of what he does are named.</summary>
    internal static class DeedClass
    {
        private const string KEY = "classname", CHARACTER = "character_";

        /// <summary>As the level writes it; empty for a body without words.</summary>
        public static string Of(Fighter who) =>
            who.Body.Words != null && who.Body.Words.TryGetValue(KEY, out string name) ? name : string.Empty;

        /// <summary>Whether his is a class as the party has them. Somebody else can have one too.</summary>
        public static bool IsCharacter(Fighter who) =>
            Of(who).StartsWith(CHARACTER, StringComparison.OrdinalIgnoreCase);

        /// <summary>A script in the folder of his class.</summary>
        public static string Script(Fighter who, string name) => $"battle/{Of(who)}/{name}";
    }
}
