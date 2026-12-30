using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Settings
{
    /// <summary>
    /// The files of settings: those among the game's files, and those in the folder where we write. In the program that
    /// is the same folder, and ours take the place of the game's. Each owner has a folder in it.
    /// </summary>
    internal sealed class SaveFiles
    {
        private const string FOLDER = "save";
        private const string FILE = "settings.cfg";

        private static readonly char[] SLASHES = { '/', '\\' };

        private readonly IGameFiles files;
        private readonly string folder;
        private readonly Action<string> log;

        // The owners of whom a file is there that could not be read.
        private readonly HashSet<string> unread = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <param name="folder">Where ours are.</param>
        public SaveFiles(IGameFiles files, string folder, Action<string> log)
        {
            this.files = files;
            this.folder = Path.Combine(folder, FOLDER);
            this.log = log;
        }

        /// <summary>
        /// Whether one of the owner's files could not be read the last time, and nothing was written since. It may be
        /// whole, and more than what is known of him.
        /// </summary>
        public bool IsUnread(string owner) => unread.Contains(owner);

        /// <summary>Reads an owner's lines, first the game's and then ours, as far as they are there.</summary>
        public IReadOnlyList<string> Read(string owner)
        {
            unread.Remove(owner);
            string path = $"{FOLDER}/{owner}/{FILE}";
            string place = PlaceOf(owner);
            var texts = new List<string>();
            foreach ((string name, Func<byte[]> read) in new (string, Func<byte[]>)[]
            {
                (path, () => files.TryRead(path, out byte[] file) ? file : null),
                (place, () => ReadOurs(place)),
            })
            {
                try
                {
                    byte[] file = read();
                    if (file != null)
                    {
                        texts.Add(GameText.ENCODING.GetString(file));
                    }
                }
                catch (Exception trouble)
                {
                    log($"{name} cannot be read: {trouble.Message}");
                    unread.Add(owner);
                }
            }

            return texts;
        }

        /// <summary>Writes an owner's lines into our file, whatever is in it.</summary>
        public void Write(string owner, string text)
        {
            string place = PlaceOf(owner);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(place));

                // It is written whenever a menu closes, and the game goes on then: the disk is not waited for.
                WholeFile.Write(place, GameText.ENCODING.GetBytes(text), isAwaited: false);
                unread.Remove(owner);
            }
            catch (Exception trouble)
            {
                log($"{place} cannot be written: {trouble.Message}");
            }
        }

        /// <summary>
        /// The names of all owners' folders, first the game's and then ours. Some can be there twice.
        /// </summary>
        public IEnumerable<string> Owners() => OwnersOfGame().Concat(OurOwners());

        // Null when there is none. To ask for that first would not do: the answer is no for any other trouble too.
        private static byte[] ReadOurs(string place)
        {
            try
            {
                return File.ReadAllBytes(place);
            }
            catch (Exception trouble) when (trouble is FileNotFoundException || trouble is DirectoryNotFoundException)
            {
                return null;
            }
        }

        // On some computers folders can differ only in case. Owners cannot.
        private string PlaceOf(string owner)
        {
            string known = OurOwners().FirstOrDefault(
                other => string.Equals(other, owner, StringComparison.OrdinalIgnoreCase));
            return Path.Combine(folder, known ?? owner, FILE);
        }

        private IEnumerable<string> OwnersOfGame()
        {
            try
            {
                return files.Folders(FOLDER).Select(path => path.Substring(path.LastIndexOfAny(SLASHES) + 1));
            }
            catch (Exception trouble)
            {
                log($"The game's folder {FOLDER} cannot be read: {trouble.Message}");
                return Array.Empty<string>();
            }
        }

        private IEnumerable<string> OurOwners()
        {
            try
            {
                return Directory.Exists(folder)
                    ? Directory.GetDirectories(folder).Select(Path.GetFileName)
                    : Array.Empty<string>();
            }
            catch (Exception trouble)
            {
                log($"{folder} cannot be read: {trouble.Message}");
                return Array.Empty<string>();
            }
        }
    }
}
