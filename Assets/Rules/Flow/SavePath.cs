using System;
using System.Globalization;
using System.Linq;

namespace Overdue.Flow
{
    /// <summary>
    /// Where a save lies: the same path in the folder of the program and in the game's. An owner is a user, or the game
    /// itself.
    /// </summary>
    internal static class SavePath
    {
        /// <summary>The owner of the saves that are nobody's, which is no user's name.</summary>
        public const string GAMES_OWN = "global";

        /// <summary>What the file of a save ends with.</summary>
        public const string ENDING = ".sav";

        private const int LAST_SLOT = 9999;

        private const string FILE = "anoxsave";
        private const char BEHIND_OWNER = '/';

        // What would lead out of the owner's folder.
        private static readonly char[] LEADING_AWAY = { '/', '\\', ':' };

        public static bool IsSlot(int number) => number >= 0 && number <= LAST_SLOT;

        /// <summary>What a line of the console calls a save: see <see cref="IFlow.Load"/>.</summary>
        public static string NameOf(string owner, int slot) => owner + BEHIND_OWNER + TextOf(slot);

        /// <summary>The folder that the saves of an owner are in.</summary>
        public static string FolderOf(string owner) => $"save/{owner}";

        public static string Of(string owner, int slot) => PathOf(owner, FILE + TextOf(slot));

        public static string OfPicture(string owner, int slot) =>
            $"{FolderOf(owner)}/photos/anoxsaveshot{TextOf(slot)}.tga";

        /// <summary>A slot as the names of files have it.</summary>
        public static string TextOf(int slot) => slot.ToString(CultureInfo.InvariantCulture);

        /// <summary>Which slot a file is the save of, by its name in any case, without the folder.</summary>
        /// <returns>False for every other file.</returns>
        public static bool TrySlotOf(string file, out int slot)
        {
            slot = 0;
            if (!file.StartsWith(FILE, StringComparison.OrdinalIgnoreCase)
                || !file.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // With zeros before it, it is the name of another file.
            string digits = file.Substring(FILE.Length, file.Length - FILE.Length - ENDING.Length);
            return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out slot) && IsSlot(slot)
                && digits == TextOf(slot);
        }

        /// <summary>The path of the save that a line of the console names; null when it can be none.</summary>
        /// <param name="user">Whose it is when the name does not say it; null when there is nobody yet.</param>
        public static string Of(string name, string user)
        {
            if (name == null)
            {
                return null;
            }

            int end = name.IndexOf(BEHIND_OWNER);
            string owner = end < 0 ? user : name.Substring(0, end);
            string file = name.Substring(end + 1);
            if (!IsNameOfFile(owner) || !IsNameOfFile(file))
            {
                return null;
            }

            return PathOf(owner, file.All(IsDigit) ? FILE + file : file);
        }

        private static string PathOf(string owner, string file) => FolderOf(owner) + "/" + file + ENDING;

        // One of points alone is the folder itself, or the one around it.
        private static bool IsNameOfFile(string text) =>
            text != null && text.Trim('.', ' ').Length > 0 && text.IndexOfAny(LEADING_AWAY) < 0;

        private static bool IsDigit(char letter) => letter >= '0' && letter <= '9';
    }
}
