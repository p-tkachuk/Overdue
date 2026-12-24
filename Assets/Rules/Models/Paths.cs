namespace Overdue.Models
{
    /// <summary>Paths as the game's data writes them.</summary>
    internal static class Paths
    {
        private const char SLASH = '/';
        private const char BACKSLASH = '\\';

        /// <summary>A path whose folders are apart by slashes only.</summary>
        public static string Clean(string path) => path.Replace(BACKSLASH, SLASH);

        /// <summary>A file by its name in the folder of another one.</summary>
        public static string Beside(string path, string name)
        {
            string clean = Clean(path);
            return clean.Substring(0, clean.LastIndexOf(SLASH) + 1) + Clean(name);
        }
    }
}
