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

        private const int LAST_SLOT = 9999;

        private const string FILE = "anoxsave";
        private const char BEHIND_OWNER = '/';

        // What would lead out of the owner's folder.
        private static readonly char[] LEADING_AWAY = { '/', '\\', ':' };

        public static bool IsSlot(int number) => number >= 0 && number <= LAST_SLOT;

        /// <summary>What a line of the console calls a save: see <see cref="IFlow.Load"/>.</summary>
        public static string NameOf(string owner, int slot) => owner + BEHIND_OWNER + TextOf(slot);

        public static string Of(string owner, int slot) => PathOf(owner, FILE + TextOf(slot));

        public static string OfPicture(string owner, int slot) => $"save/{owner}/photos/anoxsaveshot{TextOf(slot)}.tga";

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

        private static string PathOf(string owner, string file) => $"save/{owner}/{file}.sav";

        private static string TextOf(int slot) => slot.ToString(CultureInfo.InvariantCulture);

        // One of points alone is the folder itself, or the one around it.
        private static bool IsNameOfFile(string text) =>
            text != null && text.Trim('.', ' ').Length > 0 && text.IndexOfAny(LEADING_AWAY) < 0;

        private static bool IsDigit(char letter) => letter >= '0' && letter <= '9';
    }
}
