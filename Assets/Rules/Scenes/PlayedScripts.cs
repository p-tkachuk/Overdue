using System;

namespace Overdue.Scenes
{
    /// <summary>
    /// Says which scripts are played and not watched: those of the flight through the hive, over which the player shoots
    /// and chooses his way. They follow one another in circles until he has chosen, so that a skip would go round in
    /// them for as long as it may. The game's data does not tell them from its scenes.
    /// </summary>
    internal static class PlayedScripts
    {
        private const string FLIGHT = "hivebay/";

        // In the same folder are what comes before the flight, and what is seen when a guard is beaten.
        private const string BEFORE_IT = "_realintro";
        private const string BEATEN = "_victory";

        /// <param name="script">The name of a script as it was asked for.</param>
        public static bool Has(string script) =>
            script.StartsWith(FLIGHT, StringComparison.OrdinalIgnoreCase)
            && !script.EndsWith(BEFORE_IT, StringComparison.OrdinalIgnoreCase)
            && !script.EndsWith(BEATEN, StringComparison.OrdinalIgnoreCase);
    }
}
