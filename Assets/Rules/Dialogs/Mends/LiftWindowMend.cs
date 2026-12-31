using System;
using System.Linq;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has the window that starts the ride of a lift heard when the player points at one of its buttons. The dialogs
    /// have the sound, but ask for it under a name that nothing ever sets.
    /// </summary>
    internal static class LiftWindowMend
    {
        private const string FILE = "global08";

        // The entry that runs while the window is open.
        private const int BANK = 1, WHILE_OPEN = 801;

        private const string ASKED = "@elev_bank", MEANT = "elev_bank";

        public static void Apply(MendedFile file)
        {
            if (file.Is(FILE) && file.Switch(BANK, WHILE_OPEN) is SwitchEntry entry)
            {
                file.Put(BANK, WHILE_OPEN, entry.Commands.Select(one => one.Renamed(Rename)).ToArray());
            }
        }

        private static string Rename(string name) =>
            string.Equals(name.Trim(), ASKED, StringComparison.OrdinalIgnoreCase) ? MEANT : name;
    }
}
