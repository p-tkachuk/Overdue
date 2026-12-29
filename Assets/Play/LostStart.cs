using System;

namespace Overdue.Play
{
    /// <summary>
    /// Has the way back from the strip end by the lab, for the player who has the lab's door mended. The game's data
    /// asks there for a start that the tunnel does not have, so that one comes in at its other end. It is ours, not the
    /// game's.
    /// </summary>
    internal static class LostStart
    {
        private const string MAP = "servicetunnel";
        private const string MISSING = "fromsunstrip";
        private const string INSTEAD = "fromlabbuilding";

        /// <param name="start">What the way there asks for; null for the map's usual one.</param>
        /// <returns>The start to come in at: the same one, but for that way.</returns>
        public static string Mended(string mapName, string start) =>
            Is(mapName, MAP) && Is(start, MISSING) ? INSTEAD : start;

        private static bool Is(string name, string known) =>
            string.Equals(name, known, StringComparison.OrdinalIgnoreCase);
    }
}
