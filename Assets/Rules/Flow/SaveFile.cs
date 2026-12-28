using System;
using System.IO;

namespace Overdue.Flow
{
    /// <summary>
    /// The file of a save, in a slot or of a story alone, as the disk had it when it was looked for.
    /// </summary>
    internal sealed class SaveFile
    {
        private readonly FileInfo file;

        /// <param name="slot">Null for that of a story alone.</param>
        /// <param name="isOurs">Whether it is in the folder of the program, and not in the game's.</param>
        public SaveFile(FileInfo file, string user, int? slot, bool isOurs)
        {
            this.file = file;
            Slot = slot;
            IsOurs = isOurs;
            PicturePath = slot is int number ? SavePath.OfPicture(user, number) : null;
        }

        /// <summary>Null for the save of a story alone.</summary>
        public int? Slot { get; }

        public bool IsOurs { get; }

        /// <summary>
        /// The path of the picture that belongs to it, in the same one of the two folders; null when it never has one.
        /// </summary>
        public string PicturePath { get; }

        public string Place => file.FullName;

        /// <summary>What <see cref="IFlow.Load"/> finds it by.</summary>
        public string SaveName => Slot is int slot ? SavePath.TextOf(slot) : Path.GetFileNameWithoutExtension(Name);

        /// <summary>As the disk has it, with its ending.</summary>
        public string Name => file.Name;

        public long Length => file.Length;

        /// <summary>
        /// When it was written, by a clock that is never put back, as the one on the wall is in autumn.
        /// </summary>
        public DateTime WrittenUtc => file.LastWriteTimeUtc;
    }
}
