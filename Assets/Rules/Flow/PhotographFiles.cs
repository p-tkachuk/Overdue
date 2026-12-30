using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Overdue.Files;
using Overdue.Pictures;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// The photographs beside a save. Each place has two files: the picture, and the list of who is seen in
    /// it.
    /// </summary>
    internal sealed class PhotographFiles
    {
        // Without the ending. The number of the place begins at 1.
        private const string FILE = "photo{0:00}";
        private const string PICTURE = ".tga";
        private const string LIST = ".dat";

        private readonly IGameFiles files;
        private readonly OwnFiles ownFiles;
        private readonly IPictures pictures;
        private readonly Action<string> log;

        public PhotographFiles(IGameFiles files, OwnFiles ownFiles, IPictures pictures, Action<string> log)
        {
            this.files = files;
            this.ownFiles = ownFiles;
            this.pictures = pictures;
            this.log = log;
        }

        /// <summary>
        /// Writes those of a story, in the place of those that an older save has left there. An empty place has no
        /// files afterwards, nor has one whose picture cannot be written. May be asked from any thread.
        /// </summary>
        /// <param name="folder">Its path. It need not be there yet.</param>
        /// <param name="photographs">By their places, null for an empty one. Nobody changes the list meanwhile.</param>
        public void Write(string folder, IReadOnlyList<Photograph> photographs)
        {
            for (int place = 0; place < photographs.Count; place++)
            {
                string path = PathOf(folder, place);
                Photograph photograph = photographs[place];
                byte[] picture = photograph == null ? null : pictures.Write(photograph.Picture);
                bool hasPicture = ownFiles.WriteOrDelete(path + PICTURE, picture);
                ownFiles.WriteOrDelete(path + LIST, hasPicture ? SeenLines.Write(photograph.Seen) : null);
            }
        }

        /// <summary>
        /// Gives a story those that lie beside its save. A place without a picture that can be read is empty.
        /// </summary>
        public void Read(FoundSave save, Photographs photographs)
        {
            if (save.PhotographFolder == null)
            {
                return;
            }

            for (int place = 0; place < Photographs.COUNT; place++)
            {
                string path = PathOf(save.PhotographFolder, place);
                Picture picture = ReadPicture(path + PICTURE, save.IsOurs);
                photographs[place] = picture == null
                    ? null : new Photograph(picture, ReadSeen(path + LIST, save.IsOurs));
            }
        }

        private Picture ReadPicture(string path, bool isOurs)
        {
            try
            {
                return TryRead(path, isOurs, out byte[] file) ? pictures.Decode(path, file) : null;
            }
            catch (Exception problem) when (problem is InvalidDataException || problem is IOException)
            {
                log($"{path} is no picture that can be read: {problem.Message}");
                return null;
            }
        }

        // Nobody, when there is no list.
        private IReadOnlyList<Photographed> ReadSeen(string path, bool isOurs)
        {
            try
            {
                return TryRead(path, isOurs, out byte[] file) ? SeenLines.Read(file) : Array.Empty<Photographed>();
            }
            catch (IOException problem)
            {
                log($"{path} cannot be read: {problem.Message}");
                return Array.Empty<Photographed>();
            }
        }

        private bool TryRead(string path, bool isOurs, out byte[] file)
        {
            if (!isOurs)
            {
                return files.TryRead(path, out file);
            }

            file = null;
            return ownFiles.Has(path) && ownFiles.TryRead(path, out file);
        }

        private static string PathOf(string folder, int place) =>
            folder + "/" + string.Format(CultureInfo.InvariantCulture, FILE, place + 1);
    }
}
