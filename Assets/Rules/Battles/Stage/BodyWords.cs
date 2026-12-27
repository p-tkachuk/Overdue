using System;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// What the words of a body say, and the marks in the record of a fighter. A word that is not there is an empty
    /// one.
    /// </summary>
    internal static class BodyWords
    {
        /// <summary>The word for the class of anything in a level.</summary>
        public const string CLASS = "classname";

        // Marks. They count when they are there, whatever their value.
        private const string NO_MOVE = "nomove", NO_ROTATE = "norotate", NO_VANISH = "novanish";

        public static string Of(Entity body, string key) =>
            body.Words != null && body.Words.TryGetValue(key, out string value) ? value : string.Empty;

        public static string ClassOf(Entity body) => Of(body, CLASS);

        /// <summary>Whether a word of somebody is this one. Case does not count.</summary>
        public static bool Is(Entity body, string key, string value) =>
            string.Equals(Of(body, key), value, StringComparison.OrdinalIgnoreCase);

        public static bool IsOfParty(Fighter who) => who.Side == Side.Party;

        /// <summary>Whether he is rooted where he is, and comes to no spot by himself.</summary>
        public static bool IsRooted(Fighter who) => who.Record.Has(NO_MOVE);

        /// <summary>Whether he does not turn to those he fights.</summary>
        public static bool KeepsFacing(Fighter who) => who.Record.Has(NO_ROTATE);

        /// <summary>Whether he stays in the level when he is dead, and after the battle.</summary>
        public static bool Stays(Fighter who) => who.Record.Has(NO_VANISH);
    }
}
