using System;
using System.IO;
using System.Linq;
using Overdue.Settings;

namespace Overdue.App
{
    /// <summary>Who plays when the program starts: nobody has logged in then.</summary>
    internal static class LastUser
    {
        private const string SAVES_FOLDER = "save";

        // For an account whose name no user can have.
        private const string ANYBODY = "Player";

        /// <summary>
        /// The user for whom a file was written last, by the game or by this program. When there is none, the name of the
        /// account on this computer.
        /// </summary>
        /// <param name="data">The folder with the game's data.</param>
        /// <param name="ours">The folder in which this program writes.</param>
        public static string Find(ISettings settings, string data, string ours)
        {
            string last = settings.Users()
                .Select(name => (Name: name, Time: Later(Written(data, name), Written(ours, name))))
                .Where(user => user.Time > DateTime.MinValue)
                .OrderByDescending(user => user.Time)
                .Select(user => user.Name).FirstOrDefault();
            string account = Environment.UserName;
            return last ?? (settings.IsUserName(account) ? account : ANYBODY);
        }

        private static DateTime Written(string root, string user)
        {
            var folder = new DirectoryInfo(Path.Combine(root, SAVES_FOLDER, user));
            try
            {
                return folder.Exists
                    ? folder.EnumerateFiles().Select(file => file.LastWriteTimeUtc).DefaultIfEmpty().Max()
                    : default;
            }
            catch (Exception trouble) when (trouble is IOException || trouble is UnauthorizedAccessException)
            {
                return default;
            }
        }

        private static DateTime Later(DateTime one, DateTime other) => one > other ? one : other;
    }
}
