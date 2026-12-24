using System.IO;

namespace Overdue.Basics
{
    /// <summary>Checks values read from files before they are used.</summary>
    public static class FormatGuard
    {
        /// <exception cref="InvalidDataException">The file is not as it has to be.</exception>
        public static void Require(bool isValid, string message)
        {
            if (!isValid)
            {
                throw new InvalidDataException(message);
            }
        }

        /// <exception cref="InvalidDataException">The stretch is not wholly inside its data.</exception>
        public static void RequireRange(long totalLength, long offset, long length, string what)
        {
            Require(offset >= 0 && length >= 0 && offset + length <= totalLength,
                $"{what} lies outside its data (offset {offset}, length {length}, total {totalLength}).");
        }
    }
}
