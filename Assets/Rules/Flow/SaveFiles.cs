using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Files;

namespace Overdue.Flow
{
    /// <summary>Finds the saves of a user and their pictures, in the folder of the program and in the game's.</summary>
    internal sealed class SaveFiles
    {
        private readonly IGameFiles files;
        private readonly DiskFiles disk;
        private readonly string ownFolder;

        public SaveFiles(IGameFiles files, DiskFiles disk, string ownFolder)
        {
            this.files = files;
            this.disk = disk;
            this.ownFolder = ownFolder;
        }

        /// <summary>
        /// Those in a slot, one for each at most. Where we have one the game's does not count, whatever is wrong with
        /// ours.
        /// </summary>
        public IReadOnlyCollection<SaveFile> Of(string user)
        {
            string folder = SavePath.FolderOf(user);
            var bySlot = new Dictionary<int, SaveFile>();
            foreach (FileInfo file in disk.In(PlaceOfOurs(folder)))
            {
                Add(file, true);
            }

            foreach (FileInfo file in OfGame(folder))
            {
                Add(file, false);
            }

            return bySlot.Values;

            void Add(FileInfo file, bool isOurs)
            {
                if (SavePath.TrySlotOf(file.Name, out int slot) && !bySlot.ContainsKey(slot))
                {
                    bySlot.Add(slot, new SaveFile(file, user, slot, isOurs));
                }
            }
        }

        /// <returns>False when there is none in the folder that the save is in.</returns>
        public bool TryFindPicture(SaveFile save, out string place)
        {
            if (!save.IsOurs)
            {
                return files.TryFind(save.PicturePath, out place);
            }

            place = PlaceOfOurs(save.PicturePath);
            return File.Exists(place);
        }

        // The game's files are known by names in any case. How one is really written, only its folder on the disk says.
        private IEnumerable<FileInfo> OfGame(string folder)
        {
            var places = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in files.List(folder, SavePath.ENDING))
            {
                if (SavePath.TrySlotOf(Path.GetFileName(path), out _) && files.TryFind(path, out string place))
                {
                    places.Add(Path.GetFullPath(place));
                }
            }

            return places.Select(Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(disk.In).Where(file => places.Contains(file.FullName));
        }

        private string PlaceOfOurs(string path) => ownFolder + "/" + path;
    }
}
