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

        // Behind it the file of a story alone has the second at which it was written, in so many digits.
        private const string FILE_OF_STORY = "newsave";
        private const string DIGITS_OF_SIXTEEN = "0123456789ABCDEFabcdef";
        private const int DIGITS = 8;

        private const char BEHIND_OWNER = '/';
        private const char BEHIND_FOLDER = '/';

        // What would lead out of the owner's folder.
        private static readonly char[] LEADING_AWAY = { '/', '\\', ':' };

        // The seconds are counted from here on.
        private static readonly DateTime BEGINNING = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static bool IsSlot(int number) => number >= 0 && number <= LAST_SLOT;

        /// <summary>What a line of the console calls a save: see <see cref="IFlow.Load"/>.</summary>
        public static string NameOf(string owner, int slot) => owner + BEHIND_OWNER + TextOf(slot);

        /// <summary>The folder that the saves of an owner are in.</summary>
        public static string FolderOf(string owner) => $"save/{owner}";

        public static string Of(string owner, int slot) => PathOf(owner, FILE + TextOf(slot));

        public static string OfPicture(string owner, int slot) =>
            $"{FolderOf(owner)}/photos/anoxsaveshot{TextOf(slot)}.tga";

        /// <summary>The folder with the photographs that belong to the save of a slot.</summary>
        /// <param name="save">The path of the save.</param>
        /// <returns>Null for a save that is in no slot, which has none.</returns>
        public static string OfPhotographs(string save)
        {
            int end = save.LastIndexOf(BEHIND_FOLDER);
            return TrySlotOf(save.Substring(end + 1), out int slot)
                ? $"{save.Substring(0, end)}/photos/{FILE}{TextOf(slot)}" : null;
        }

        /// <summary>The same for the save of a story alone, which has some only when we have written it.</summary>
        /// <returns>Null for a save that is not called like one.</returns>
        public static string OfPhotographsOfStory(string save)
        {
            int end = save.LastIndexOf(BEHIND_FOLDER);
            string file = save.Substring(end + 1);
            return IsOfStory(file)
                ? $"{save.Substring(0, end)}/photos/{file.Substring(0, file.Length - ENDING.Length)}" : null;
        }

        /// <summary>The path of the save of a story alone.</summary>
        /// <param name="written">By the clock on the wall, in UTC.</param>
        public static string OfStory(string owner, DateTime written)
        {
            long seconds = (written.Ticks - BEGINNING.Ticks) / TimeSpan.TicksPerSecond;
            return PathOf(owner, FILE_OF_STORY + seconds.ToString($"X{DIGITS}", CultureInfo.InvariantCulture));
        }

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

        /// <summary>Whether a file is the save of a story alone, by its name in any case, without the folder.</summary>
        public static bool IsOfStory(string file) =>
            file.Length == FILE_OF_STORY.Length + DIGITS + ENDING.Length
            && file.StartsWith(FILE_OF_STORY, StringComparison.OrdinalIgnoreCase)
            && file.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase)
            && file.Substring(FILE_OF_STORY.Length, DIGITS).All(DIGITS_OF_SIXTEEN.Contains);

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
