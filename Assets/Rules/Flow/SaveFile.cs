using System;
using System.IO;

namespace Overdue.Flow
{
    /// <summary>The file of a save in a slot, as the disk had it when it was looked for.</summary>
    internal sealed class SaveFile
    {
        private readonly FileInfo file;

        /// <param name="isOurs">Whether it is in the folder of the program, and not in the game's.</param>
        public SaveFile(FileInfo file, string user, int slot, bool isOurs)
        {
            this.file = file;
            Slot = slot;
            IsOurs = isOurs;
            PicturePath = SavePath.OfPicture(user, slot);
        }

        public int Slot { get; }

        public bool IsOurs { get; }

        /// <summary>The path of the picture that belongs to it, in the same one of the two folders.</summary>
        public string PicturePath { get; }

        public string Place => file.FullName;

        /// <summary>As the disk has it, with its ending.</summary>
        public string Name => file.Name;

        public long Length => file.Length;

        /// <summary>When it was written, by the clock on the wall.</summary>
        public DateTime Written => file.LastWriteTime;

        /// <summary>The same by a clock that is never put back, as the one on the wall is in autumn.</summary>
        public DateTime WrittenUtc => file.LastWriteTimeUtc;
    }
}
