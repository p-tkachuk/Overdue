using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>
    /// Takes paths that differ only in case, in / and \, or in a separator before them, for the same. It makes no new
    /// text for that, as paths are compared many times in every frame.
    /// </summary>
    internal sealed class PathComparer : IEqualityComparer<string>
    {
        private const int HASH_FACTOR = 31;
        private const char SEPARATOR = '/';

        // A dot and three characters.
        private const int ENDING_LENGTH = 4;

        private readonly bool goesByEnding;

        /// <param name="goesByEnding">Whether paths that differ in their endings alone are different ones.</param>
        public PathComparer(bool goesByEnding = true)
        {
            this.goesByEnding = goesByEnding;
        }

        public bool Equals(string one, string other)
        {
            if (ReferenceEquals(one, other))
            {
                return true;
            }

            if (one == null || other == null)
            {
                return false;
            }

            int from = BeginningOf(one), fromOther = BeginningOf(other);
            int length = EndOf(one) - from;
            if (length != EndOf(other) - fromOther)
            {
                return false;
            }

            for (int index = 0; index < length; index++)
            {
                char letter = one[from + index], itsLetter = other[fromOther + index];
                if (letter != itsLetter && Plain(letter) != Plain(itsLetter))
                {
                    return false;
                }
            }

            return true;
        }

        public int GetHashCode(string path)
        {
            int hash = 0;
            int end = EndOf(path);
            for (int index = BeginningOf(path); index < end; index++)
            {
                hash = unchecked(hash * HASH_FACTOR + Plain(path[index]));
            }

            return hash;
        }

        private static int BeginningOf(string path)
        {
            int index = 0;
            while (index < path.Length && Plain(path[index]) == SEPARATOR)
            {
                index++;
            }

            return index;
        }

        // Behind the last character that counts. A path of an ending or of separators alone counts whole.
        private int EndOf(string path)
        {
            int dot = path.Length - ENDING_LENGTH;
            if (goesByEnding || dot <= BeginningOf(path) || path[dot] != '.')
            {
                return path.Length;
            }

            for (int index = dot + 1; index < path.Length; index++)
            {
                if (Plain(path[index]) == SEPARATOR)
                {
                    return path.Length;
                }
            }

            return dot;
        }

        private static char Plain(char letter) => letter == '\\' ? SEPARATOR : char.ToUpperInvariant(letter);
    }
}
