using System.Linq;

namespace Overdue.Scenes
{
    /// <summary>What the game's data writes for an entry of the dialogs.</summary>
    internal static class EntryNames
    {
        // Of these and nothing else the name consists that stands for no entry, such as "00:0000".
        private const string NONE = "0: ";

        public static bool IsNone(string entry) => entry.All(sign => NONE.IndexOf(sign) >= 0);
    }
}
