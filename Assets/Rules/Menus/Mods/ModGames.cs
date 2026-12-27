using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Menus
{
    /// <summary>
    /// The small games that the player has found. The dialogs tell it of each that he plays at its machine, and when
    /// one is over.
    /// </summary>
    internal sealed class ModGames
    {
        // Commands of the dialogs.
        private const string FOUND = "APE_ARCADE_RegisterGame", OVER = "APE_ARCADE_ReturnFromGame";

        // The arguments of the first, in their order. The last two can be missing.
        private const int NAME = 0, FILE = 1, ENTRY = 2, DESCRIPTION = 3, PICTURE = 4, FEWEST = 3;

        // Lines of the console. The last one opens the menu with this page.
        private const string LOAD = "loadape ", INVOKE = "invoke ", COME_BACK = "mainmenu mods";

        private static readonly StringComparer NAMES = StringComparer.OrdinalIgnoreCase;

        private readonly ModGameFiles files;
        private readonly IRequests requests;
        private readonly List<ModGame> all = new List<ModGame>();

        // Whether one goes on that was begun here, and not at its machine.
        private bool isPlayed;

        public ModGames(ModGameFiles files, ICommands dialogs, IRequests requests)
        {
            this.files = files;
            this.requests = requests;
            foreach (ModGame game in files.ReadGames().Concat(files.ReadOwn()).Where(one => !Has(one.Name)))
            {
                all.Add(game);
            }

            all.Sort((one, other) => NAMES.Compare(one.Name, other.Name));
            dialogs.Add(FOUND, Register);
            dialogs.Add(OVER, _ => End());
        }

        /// <summary>Those of the files by their names, and behind them those that he has found since.</summary>
        public IReadOnlyList<ModGame> All => all;

        /// <summary>Begins a game. When it is over, he comes back to the page.</summary>
        public void Begin(ModGame game)
        {
            isPlayed = true;
            requests.RunLine(LOAD + game.File);
            requests.RunLine(INVOKE + game.Entry);
        }

        private bool Has(string name) => all.Any(one => NAMES.Equals(one.Name, name));

        private void Register(ICall call)
        {
            if (call.Count < FEWEST)
            {
                return;
            }

            var game = new ModGame(
                call.Text(NAME), call.Text(FILE), call.Text(ENTRY), call.Text(DESCRIPTION), call.Text(PICTURE));
            if (game.IsWhole && !Has(game.Name))
            {
                all.Add(game);
                files.Add(game);
            }
        }

        private void End()
        {
            if (isPlayed)
            {
                isPlayed = false;
                requests.RunLine(COME_BACK);
            }
        }
    }
}
