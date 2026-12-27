using System;
using System.Globalization;
using Overdue.Files;

namespace Overdue.Flow
{
    /// <summary>The numbers by which the dialogs know the maps, from the game's table of them.</summary>
    internal sealed class MapNumbers
    {
        private const string TABLE = "MapCaptions";
        private const string NAME = "MapCaptionOf";

        // From the number of one map to that of the next, in bytes.
        private const int STEP = 8;
        private const int BITS_OF_BYTE = 8;

        private readonly IGameTexts texts;

        public MapNumbers(IGameTexts texts)
        {
            this.texts = texts;
        }

        /// <summary>False for a map that has no number. A map that is in the table twice has the first one.</summary>
        public bool TryFind(string mapName, out int number)
        {
            byte[] table = texts.Table(TABLE);
            for (int at = 0; at + 1 < table.Length; at += STEP)
            {
                string name = texts.Text(NAME + (at / STEP).ToString(CultureInfo.InvariantCulture));
                if (string.Equals(name, mapName, StringComparison.OrdinalIgnoreCase))
                {
                    number = table[at] | (table[at + 1] << BITS_OF_BYTE);
                    return true;
                }
            }

            number = 0;
            return false;
        }
    }
}
