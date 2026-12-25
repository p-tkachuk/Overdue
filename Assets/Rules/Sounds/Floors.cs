using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Sounds
{
    /// <summary>How floors sound, by their pictures: the table that the game has for it.</summary>
    internal sealed class Floors
    {
        private const string TABLE = "textures/textureinfo.dat";
        private const string FOLDER = "textures/";
        private const char SECTION = '#';

        // The places of the kinds in the order in which they count, by the paths of the pictures.
        private readonly Dictionary<string, int> kinds = new Dictionary<string, int>(new PathComparer());

        public Floors(IGameFiles files)
        {
            if (files.TryRead(TABLE, out byte[] file))
            {
                Read(GameText.ENCODING.GetString(file));
            }
        }

        /// <summary>One of <see cref="StepNames.FLOORS"/>; null for a picture that is of none.</summary>
        /// <param name="picture">As a map names it, such as "textures/bricks/wall".</param>
        public string KindOf(string picture) =>
            kinds.TryGetValue(picture, out int kind) ? StepNames.FLOORS[kind] : null;

        private void Read(string text)
        {
            int none = StepNames.FLOORS.Count;
            int kind = none;
            foreach (string word in text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word[0] == SECTION)
                {
                    kind = StepNames.FLOORS
                        .TakeWhile(name => !name.Equals(word.Substring(1), StringComparison.OrdinalIgnoreCase))
                        .Count();
                }
                else if (kind < none && !(kinds.TryGetValue(FOLDER + word, out int other) && other < kind))
                {
                    kinds[FOLDER + word] = kind;
                }
            }
        }

        // Takes paths for the same that differ only in the case and in the way of their slashes.
        private sealed class PathComparer : IEqualityComparer<string>
        {
            private const int FACTOR = 31;

            public bool Equals(string one, string other)
            {
                bool isSame = one.Length == other.Length;
                for (int index = 0; isSame && index < one.Length; index++)
                {
                    isSame = Plain(one[index]) == Plain(other[index]);
                }

                return isSame;
            }

            public int GetHashCode(string path)
            {
                int hash = 0;
                foreach (char letter in path)
                {
                    hash = unchecked(hash * FACTOR + Plain(letter));
                }

                return hash;
            }

            private static char Plain(char letter) => letter == '\\' ? '/' : char.ToLowerInvariant(letter);
        }
    }
}
