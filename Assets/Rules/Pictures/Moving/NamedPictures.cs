using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>
    /// The still pictures that the file of a moving one names. One that is named again and again is read once, and all
    /// of them are forgotten when the moving picture has been read.
    /// </summary>
    internal sealed class NamedPictures
    {
        private readonly PictureFinder finder;
        private readonly Dictionary<string, StillPicture> known =
            new Dictionary<string, StillPicture>(StringComparer.OrdinalIgnoreCase);

        public NamedPictures(PictureFinder finder)
        {
            this.finder = finder;
        }

        /// <exception cref="InvalidDataException">It is missing or broken, or moves itself.</exception>
        public StillPicture Read(string name)
        {
            if (!known.TryGetValue(name, out StillPicture picture))
            {
                bool isThere = finder.TryFind(name, out string path, out byte[] file);
                FormatGuard.Require(isThere, $"A moving picture needs {name}, which is missing.");
                FormatGuard.Require(!MovingText.IsMoving(file), $"A moving picture needs {path}, which moves itself.");
                picture = StillPictureReader.Read(path, file);
                known.Add(name, picture);
            }

            return picture;
        }
    }
}
