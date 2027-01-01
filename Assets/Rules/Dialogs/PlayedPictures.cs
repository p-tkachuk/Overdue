using System;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Says which pictures of the dialogs go with the mouse and with what is seen in the level: those of the flight
    /// through the hive. In a wide window he can aim beyond the rim of the game's screen, and meets signs there.
    /// </summary>
    internal static class PlayedPictures
    {
        private const string FLIGHT = "gameflow/hivegame/";

        /// <param name="path">The path of a picture from the game's folder on.</param>
        public static bool Has(string path) => path.StartsWith(FLIGHT, StringComparison.OrdinalIgnoreCase);
    }
}
