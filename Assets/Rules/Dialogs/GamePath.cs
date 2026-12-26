namespace Overdue.Dialogs
{
    /// <summary>The paths of files as the lines of dialogs write them.</summary>
    internal static class GamePath
    {
        private const char SEPARATOR = '/';

        /// <summary>The path from the game's folder on, which some begin with a sign too many.</summary>
        public static string Of(string written) =>
            written.Length > 0 && written[0] == SEPARATOR ? written.Substring(1) : written;
    }
}
