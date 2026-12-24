using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Overdue.Files
{
    /// <summary>
    /// The files that lie on the disk by themselves. They are looked for at each call, as some are written while the
    /// program runs. All paths are in order, as <see cref="GamePath"/> gives them.
    /// </summary>
    internal sealed class LooseFiles
    {
        private readonly string root;

        /// <param name="root">The full path of the game's folder.</param>
        public LooseFiles(string root)
        {
            this.root = root;
        }

        public bool TryFind(string path, out string place)
        {
            place = PlaceOf(path);
            if (CanBeOnDisk(path) && File.Exists(place))
            {
                return true;
            }

            place = null;
            return false;
        }

        public bool TryRead(string path, out byte[] file)
        {
            file = null;
            if (!TryFind(path, out string place))
            {
                return false;
            }

            try
            {
                file = File.ReadAllBytes(place);
                return true;
            }
            catch (Exception error) when (error is FileNotFoundException || error is DirectoryNotFoundException)
            {
                // It was deleted since it was found.
                return false;
            }
        }

        /// <summary>The names of the files right in a folder; none when there is no such folder.</summary>
        public IEnumerable<string> FilesIn(string folder) => NamesIn(folder, Directory.GetFiles);

        /// <summary>The names of the folders right in a folder; none when there is no such folder.</summary>
        public IEnumerable<string> FoldersIn(string folder) => NamesIn(folder, Directory.GetDirectories);

        private IEnumerable<string> NamesIn(string folder, Func<string, string[]> list)
        {
            string place = PlaceOf(folder);
            if (!CanBeOnDisk(folder) || !Directory.Exists(place))
            {
                return Array.Empty<string>();
            }

            try
            {
                return list(place).Select(Path.GetFileName);
            }
            catch (DirectoryNotFoundException)
            {
                // It was deleted since it was found.
                return Array.Empty<string>();
            }
        }

        private string PlaceOf(string path) =>
            Path.Combine(root, path.Replace(GamePath.SEPARATOR, Path.DirectorySeparatorChar));

        /// <summary>
        /// Windows has no names that end in a space or a dot. It leaves these out of a path without a word, and would
        /// give the file of another name.
        /// </summary>
        private static bool CanBeOnDisk(string path) =>
            !path.Split(GamePath.SEPARATOR).Any(name => name.EndsWith(' ') || name.EndsWith('.'));
    }
}
