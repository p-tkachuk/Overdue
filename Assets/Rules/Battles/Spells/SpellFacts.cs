using System;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>What spells go by of somebody in a battle.</summary>
    internal static class SpellFacts
    {
        private const string CLASS_KEY = "classname";
        private const string PARTY_CLASS = "character_";

        /// <summary>The class of his body, which is in the names of his own scripts; empty for none.</summary>
        public static string ClassOf(Fighter who) =>
            who.Body?.Words != null && who.Body.Words.TryGetValue(CLASS_KEY, out string name) ? name : string.Empty;

        /// <summary>Whether he looks like one of those who can be in the party, whatever his side is.</summary>
        public static bool IsCharacter(Fighter who) =>
            ClassOf(who).StartsWith(PARTY_CLASS, StringComparison.OrdinalIgnoreCase);

        /// <summary>Whether an effect is on him, however weak.</summary>
        public static bool Has(Fighter who, string effect) => who.Effects.Any(one => one.Name == effect);
    }
}
