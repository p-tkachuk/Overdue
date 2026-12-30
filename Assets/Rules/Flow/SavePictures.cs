using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Pictures;

namespace Overdue.Flow
{
    /// <summary>
    /// The pictures of the saves in the list. A hard disk takes from some hundredths up to some tenths of a second for
    /// one, so they are read behind the game as soon as the list is made, and kept as long as their saves are in it and
    /// have not been written anew. May be asked from several threads.
    /// </summary>
    internal sealed class SavePictures
    {
        private readonly SaveFiles saveFiles;
        private readonly DiskFiles disk;
        private readonly IPictures pictures;
        private readonly Action<string> log;

        // It is also the lock for all that changes here.
        private readonly WorkBehind behind;

        // Those of the last list, by the places of the saves.
        private Dictionary<string, SavePicture> known = new Dictionary<string, SavePicture>();

        public SavePictures(SaveFiles saveFiles, DiskFiles disk, IPictures pictures, Action<string> log)
        {
            this.saveFiles = saveFiles;
            this.disk = disk;
            this.pictures = pictures;
            this.log = log;
            behind = new WorkBehind(log);
        }

        /// <summary>Has those read that are not there yet, one after the other, and does not wait for it.</summary>
        /// <param name="saves">The whole list.</param>
        /// <returns>One for each save, in the same order.</returns>
        public IReadOnlyList<SavePicture> Of(IReadOnlyList<SaveFile> saves)
        {
            var all = new SavePicture[saves.Count];
            var listed = new Dictionary<string, SavePicture>(StringComparer.OrdinalIgnoreCase);
            lock (behind)
            {
                for (int index = 0; index < all.Length; index++)
                {
                    SaveFile save = saves[index];
                    DateTime? written = saveFiles.WhenPictureWritten(save);
                    if (!known.TryGetValue(save.Place, out SavePicture one) || !one.IsOf(save, written) || one.IsMissing)
                    {
                        one = Begin(save, written);
                    }

                    all[index] = listed[save.Place] = one;
                }

                known = listed;
            }

            return all;
        }

        private SavePicture Begin(SaveFile save, DateTime? written)
        {
            var begun = new SavePicture(save, written);
            if (save.PicturePath != null)
            {
                behind.Add($"Reading {save.PicturePath}", () => Read(save, begun));
            }

            return begun;
        }

        private void Read(SaveFile save, SavePicture to)
        {
            Picture read = null;
            try
            {
                read = ReadOrNull(save);
            }
            finally
            {
                to.Finish(read);
            }
        }

        private Picture ReadOrNull(SaveFile save)
        {
            if (!saveFiles.TryFindPicture(save, out string place) || !disk.TryRead(place, out byte[] content))
            {
                return null;
            }

            try
            {
                return pictures.Decode(save.PicturePath, content);
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"{place} is no picture that can be read: {problem.Message}");
                return null;
            }
        }
    }

    /// <summary>The picture of one save, from when it is wanted. Another thread puts it in.</summary>
    internal sealed class SavePicture
    {
        private readonly DateTime saveWritten;
        private readonly long saveLength;
        private readonly DateTime? written;
        private volatile Picture value;
        private volatile bool isRead;

        /// <param name="written">When its own file was written, in UTC; null when there was none.</param>
        public SavePicture(SaveFile save, DateTime? written)
        {
            this.written = written;
            saveWritten = save.WrittenUtc;
            saveLength = save.Length;
        }

        /// <summary>Null as long as it is being read, and when there is none.</summary>
        public Picture Value => value;

        /// <summary>Whether it was looked for in vain. It may be there the next time.</summary>
        public bool IsMissing => isRead && value == null;

        /// <summary>
        /// Whether the save is still the one that it was read for, and its own file too: that is written a moment behind
        /// the save, and a list can have been made in between.
        /// </summary>
        /// <param name="writtenNow">When its own file was written, as the disk has it now.</param>
        public bool IsOf(SaveFile save, DateTime? writtenNow) =>
            save.WrittenUtc == saveWritten && save.Length == saveLength && writtenNow == written;

        /// <param name="read">Null when there is none.</param>
        public void Finish(Picture read)
        {
            value = read;
            isRead = true;
        }
    }
}
