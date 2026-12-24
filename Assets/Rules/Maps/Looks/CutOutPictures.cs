using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Maps
{
    /// <summary>The list of the pictures that are cut out along their alpha, such as grates and leaves.</summary>
    internal sealed class CutOutPictures
    {
        private const string FILE = "textures/textureinfo.dat";
        private const char SECTION_MARK = '#';
        private const string CUT_OUT_SECTION = "#alphatest";

        private static readonly char[] BLANKS = { ' ', '\t', '\r', '\n', '\v', '\f', '\0' };

        // With slashes only, as MapPictures has them.
        private readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private CutOutPictures()
        {
        }

        /// <summary>Reads the list. Without its file nothing is cut out.</summary>
        public static CutOutPictures Read(IGameFiles files)
        {
            var pictures = new CutOutPictures();
            if (!files.TryRead(FILE, out byte[] file))
            {
                return pictures;
            }

            bool isCutOut = false;
            string[] words = GameText.ENCODING.GetString(file).Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                if (word[0] == SECTION_MARK)
                {
                    isCutOut = word.Equals(CUT_OUT_SECTION, StringComparison.OrdinalIgnoreCase);
                }
                else if (isCutOut)
                {
                    pictures.names.Add(MapPictures.NameOf(word));
                }
            }

            return pictures;
        }

        /// <param name="name">The picture's name with its folder.</param>
        public bool Contains(string name) => names.Contains(name);
    }
}
