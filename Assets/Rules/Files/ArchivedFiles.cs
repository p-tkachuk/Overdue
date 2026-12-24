using System;
using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>
    /// What all archives together contain, by the whole paths from the game's folder. Where several have the same file,
    /// the archive that was added first gives it. All paths asked for are in order, as <see cref="GamePath"/> gives them.
    /// </summary>
    internal sealed class ArchivedFiles
    {
        private readonly Dictionary<string, Entry> files =
            new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Folder> folders =
            new Dictionary<string, Folder>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Adds an archive's entries, behind those of the archives before it.</summary>
        /// <param name="folder">The folder its entries lie in; null when they are named by the whole path.</param>
        public void Add(IGameArchive archive, string folder)
        {
            foreach (string name in archive.EntryNames)
            {
                // Nobody can ask for an entry whose name is no path.
                if (GamePath.TryOrder(name, out string inside))
                {
                    string path = folder == null ? inside : folder + GamePath.SEPARATOR + inside;
                    AddFile(path, new Entry(archive, name));
                }
            }
        }

        public bool TryRead(string path, out byte[] file)
        {
            if (files.TryGetValue(path, out Entry entry))
            {
                return entry.Archive.TryRead(entry.Name, out file);
            }

            file = null;
            return false;
        }

        /// <summary>The names of the files right in a folder; none when there is no such folder.</summary>
        public IEnumerable<string> FilesIn(string folder) =>
            folders.TryGetValue(folder, out Folder found) ? found.Files : (IEnumerable<string>)Array.Empty<string>();

        /// <summary>The names of the folders right in a folder; none when there is no such folder.</summary>
        public IEnumerable<string> FoldersIn(string folder) =>
            folders.TryGetValue(folder, out Folder found) ? found.Folders : (IEnumerable<string>)Array.Empty<string>();

        private void AddFile(string path, Entry entry)
        {
            if (files.TryAdd(path, entry) && TrySplit(path, out string folder, out string name))
            {
                FolderAt(folder).Files.Add(name);
            }
        }

        /// <summary>The folder at a path, which is made, with those above it, when it is new.</summary>
        private Folder FolderAt(string path)
        {
            if (!folders.TryGetValue(path, out Folder folder))
            {
                folder = new Folder();
                folders.Add(path, folder);
                if (TrySplit(path, out string above, out string name))
                {
                    FolderAt(above).Folders.Add(name);
                }
            }

            return folder;
        }

        /// <summary>Splits off the last name of a path; false when it lies in no folder.</summary>
        private static bool TrySplit(string path, out string folder, out string name)
        {
            int end = path.LastIndexOf(GamePath.SEPARATOR);
            folder = end < 0 ? null : path.Substring(0, end);
            name = path.Substring(end + 1);
            return end >= 0;
        }

        /// <summary>The names right in a folder, each once and as the archive writes it that was added first.</summary>
        private sealed class Folder
        {
            public List<string> Files { get; } = new List<string>();

            public List<string> Folders { get; } = new List<string>();
        }

        private readonly struct Entry
        {
            public Entry(IGameArchive archive, string name)
            {
                Archive = archive;
                Name = name;
            }

            public IGameArchive Archive { get; }

            /// <summary>As the archive names it.</summary>
            public string Name { get; }
        }
    }
}
