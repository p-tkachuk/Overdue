using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Overdue.Files
{
    /// <summary>
    /// The files of the installed copy. A file on the disk goes before one in a patch, and that before one in the
    /// archive of its folder.
    /// </summary>
    public sealed class GameFiles : IGameFiles
    {
        private readonly LooseFiles loose;
        private readonly ArchivedFiles archived;

        /// <param name="folder">The folder that holds the game's data.</param>
        /// <exception cref="DirectoryNotFoundException">There is no such folder.</exception>
        /// <exception cref="InvalidDataException">One of its archives cannot be read as one.</exception>
        public GameFiles(string folder)
        {
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException($"There is no folder {folder}.");
            }

            Folder = folder;
            string root = Path.GetFullPath(folder);
            loose = new LooseFiles(root);
            archived = InstalledArchives.ReadAll(root);
        }

        public string Folder { get; }

        /// <exception cref="InvalidDataException">The file is there but broken.</exception>
        /// <exception cref="IOException">The disk does not give the file.</exception>
        /// <exception cref="UnauthorizedAccessException">The disk does not give the file.</exception>
        public bool TryRead(string path, out byte[] file)
        {
            file = null;
            return GamePath.TryOrder(path, out string ordered)
                && (loose.TryRead(ordered, out file) || archived.TryRead(ordered, out file));
        }

        public bool TryFind(string path, out string place)
        {
            place = null;
            return GamePath.TryOrder(path, out string ordered) && loose.TryFind(ordered, out place);
        }

        public IReadOnlyList<string> List(string folder, string ending)
        {
            if (!GamePath.TryOrder(folder, out string ordered))
            {
                return Array.Empty<string>();
            }

            return PathsOf(
                ordered,
                loose.FilesIn(ordered).Concat(archived.FilesIn(ordered))
                    .Where(name => name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)));
        }

        public IReadOnlyList<string> Folders(string folder)
        {
            if (!GamePath.TryOrder(folder, out string ordered))
            {
                return Array.Empty<string>();
            }

            return PathsOf(ordered, loose.FoldersIn(ordered).Concat(archived.FoldersIn(ordered)));
        }

        /// <summary>
        /// The sorted paths of names in a folder. Of names that differ only in case, the first is taken. Names are sorted
        /// by their characters' numbers, with small letters as capitals.
        /// </summary>
        private static string[] PathsOf(string folder, IEnumerable<string> names) =>
            names.Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(name => folder + GamePath.SEPARATOR + name)
                .ToArray();
    }
}
