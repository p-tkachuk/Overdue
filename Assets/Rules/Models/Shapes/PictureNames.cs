using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>The names of the pictures in a model's file, one for each surface.</summary>
    internal static class PictureNames
    {
        /// <summary>The bytes of a name.</summary>
        public const int NAME = 64;

        /// <param name="start">Where the names begin.</param>
        /// <param name="path">That of the model's file, in whose folder the pictures are.</param>
        public static IReadOnlyList<string> Read(byte[] file, int start, int count, string path) =>
            Enumerable.Range(0, count)
                .Select(index => Paths.Beside(path, GameText.ReadFixed(file, start + index * NAME, NAME))).ToArray();
    }
}
