using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>
    /// Takes paths that differ only in case, or in / and \, for the same. It makes no new text for that, as paths are
    /// compared many times in every frame.
    /// </summary>
    internal sealed class PathComparer : IEqualityComparer<string>
    {
        private const int HASH_FACTOR = 31;

        public bool Equals(string one, string other)
        {
            if (ReferenceEquals(one, other))
            {
                return true;
            }

            if (one == null || other == null || one.Length != other.Length)
            {
                return false;
            }

            for (int index = 0; index < one.Length; index++)
            {
                if (one[index] != other[index] && Plain(one[index]) != Plain(other[index]))
                {
                    return false;
                }
            }

            return true;
        }

        public int GetHashCode(string path)
        {
            int hash = 0;
            foreach (char letter in path)
            {
                hash = unchecked(hash * HASH_FACTOR + Plain(letter));
            }

            return hash;
        }

        private static char Plain(char letter) => letter == '\\' ? '/' : char.ToUpperInvariant(letter);
    }
}
