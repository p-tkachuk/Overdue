using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>What the records say of somebody that matters to a talk.</summary>
    internal static class People
    {
        /// <summary>Whether it is somebody who can turn, and so can talk with others. Things cannot.</summary>
        /// <param name="who">Null for nobody.</param>
        public static bool CanTurn(Entity who, Level level) => who != null
            && (who == level.Leader
                || who.Kind?.Nature is Nature.Character or Nature.Member or Nature.Scavenger or Nature.Flyer);

        /// <summary>
        /// Whether he follows a path or somebody, and goes on with that when nothing else is to be done.
        /// </summary>
        /// <param name="who">Null for nobody.</param>
        public static bool HasWay(Entity who) => who?.Walk != null
            && (who.Walk.Corner != null || who.Walk.Follows != null);

        /// <summary>Whether he stands and waits.</summary>
        public static bool Waits(Entity who) => who.Walk != null && who.Walk.StandsUntil != 0;

        /// <summary>Whether somebody has sent him somewhere.</summary>
        public static bool HasErrand(Entity who) => who.Walk?.Errand != null;

        /// <summary>A word of its own; empty when it has none.</summary>
        public static string Word(Entity who, string key) =>
            who.Words != null && who.Words.TryGetValue(key, out string value) && value != null ? value : string.Empty;
    }
}
