using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>Checks the size that a file gives its picture, before any memory is taken for it.</summary>
    internal static class PictureSize
    {
        // Far more than any of the game's: only a damaged number is above it.
        private const int LARGEST_SIDE = 4096;

        public static void Require(long width, long height) =>
            FormatGuard.Require(
                width > 0 && width <= LARGEST_SIDE && height > 0 && height <= LARGEST_SIDE,
                $"A picture cannot be {width} by {height} pixels.");

        /// <summary>Checks that packed data can be long enough at all for what it is said to hold.</summary>
        /// <param name="mostAByte">How much a packed byte can stand for at most.</param>
        public static void RequireEnough(long packedLength, long mostAByte, long needed) =>
            FormatGuard.Require(packedLength * mostAByte >= needed, "The file is too short for its picture.");
    }
}
