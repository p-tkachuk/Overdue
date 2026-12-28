using System;

namespace Overdue.Dialogs
{
    /// <summary>Where the files of dialogs lie, by the names that dialogs have for them.</summary>
    internal static class DialogPath
    {
        // A battle's are in a folder of their own, and are named by the way there.
        private const string FOLDER = "gameflow/";
        private const string UP = "../";
        private const string BATTLES = UP + "battle/";
        private const string ENDING = ".ape";

        /// <param name="name">From their own folder, without ending.</param>
        public static string Of(string name) =>
            (name.StartsWith(BATTLES, StringComparison.OrdinalIgnoreCase) ? name.Substring(UP.Length) : FOLDER + name)
            + ENDING;
    }
}
