using System;
using System.IO;

namespace Overdue.Pictures
{
    /// <summary>
    /// Reads a file of any of the public formats. Its content says which it is; only TGA and PCX, which have no mark of
    /// their own, are told apart by the ending.
    /// </summary>
    internal static class StillPictureReader
    {
        private const string TGA_ENDING = ".tga";
        private const string PCX_ENDING = ".pcx";

        /// <exception cref="InvalidDataException">It cannot be read.</exception>
        public static StillPicture Read(string path, byte[] file)
        {
            if (PngReader.IsPng(file))
            {
                return PngReader.Read(file);
            }

            if (BmpReader.IsBmp(file))
            {
                return BmpReader.Read(file);
            }

            if (JpgReader.IsJpg(file))
            {
                return JpgReader.Read(file);
            }

            if (path.EndsWith(TGA_ENDING, StringComparison.OrdinalIgnoreCase))
            {
                return TgaReader.Read(file);
            }

            if (path.EndsWith(PCX_ENDING, StringComparison.OrdinalIgnoreCase))
            {
                return PcxReader.Read(file);
            }

            throw new InvalidDataException("The file is a picture of no known kind.");
        }
    }
}
