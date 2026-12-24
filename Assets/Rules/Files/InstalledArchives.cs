using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Overdue.Files
{
    /// <summary>Finds and opens the archives that lie in the game's folder.</summary>
    internal static class InstalledArchives
    {
        private const string FOLDER_ARCHIVE_ENDING = ".dat";
        private const string NUMBER = "number";

        private static readonly Regex PATCH = new Regex(
            @"^anox(?<number>[0-9])\.zip\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// What all archives contain: the patches from the highest number down, then the archives of the folders.
        /// </summary>
        /// <exception cref="InvalidDataException">One of them cannot be read as an archive.</exception>
        public static ArchivedFiles ReadAll(string folder)
        {
            // By our own look at the names: a search on Windows for *.dat may give .datx too.
            string[] names = Directory.GetFiles(folder).Select(Path.GetFileName).ToArray();
            var files = new ArchivedFiles();
            foreach (string name in names.Where(name => PATCH.IsMatch(name))
                         .OrderByDescending(name => PATCH.Match(name).Groups[NUMBER].Value, StringComparer.Ordinal))
            {
                files.Add(Open(folder, name, ZipGameArchive.Open), null);
            }

            foreach (string name in names.Where(IsOfFolder))
            {
                files.Add(
                    Open(folder, name, AdatArchive.Open),
                    name.Substring(0, name.Length - FOLDER_ARCHIVE_ENDING.Length));
            }

            return files;
        }

        /// <summary>Whether it is the archive of the folder it is named after.</summary>
        private static bool IsOfFolder(string name) =>
            name.Length > FOLDER_ARCHIVE_ENDING.Length
            && name.EndsWith(FOLDER_ARCHIVE_ENDING, StringComparison.OrdinalIgnoreCase);

        private static IGameArchive Open(string folder, string name, Func<string, IGameArchive> open)
        {
            try
            {
                return open(Path.Combine(folder, name));
            }
            catch (Exception error) when (error is InvalidDataException || error is IOException
                || error is UnauthorizedAccessException)
            {
                throw new InvalidDataException($"{name} cannot be read as an archive: {error.Message}", error);
            }
        }
    }
}
