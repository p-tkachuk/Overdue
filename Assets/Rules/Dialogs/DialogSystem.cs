using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Runs the dialogs of the game. Those of a story are in a <see cref="DialogsRun"/> of its own; this makes them,
    /// and has the commands that belong to the dialogs go to the ones that were made last.
    /// </summary>
    public sealed class DialogSystem : IDialogs
    {
        private readonly Surroundings around;
        private readonly CalledWords calledWords;

        // Null before the first story.
        private DialogsRun played;

        /// <summary>Adds the commands of this part to both tables.</summary>
        /// <param name="commands">The table of the commands of dialogs.</param>
        /// <param name="consoleCommands">That of the lines of the console.</param>
        /// <param name="log">Gets a line for each file that is broken, and for dialogs that run in circles.</param>
        public DialogSystem(
            IGameFiles files, ISettings settings, IConsole console, ICommands commands, ICommands consoleCommands,
            IActing acting, Dice dice, Clock clock, Holds holds, Pointer pointer, Choices choices, Action<string> log)
        {
            around = new Surroundings
            {
                Files = files,
                Settings = settings,
                Console = console,
                Commands = commands,
                Acting = acting,
                Dice = dice,
                Clock = clock,
                Holds = holds,
                Pointer = pointer,
                Choices = choices,
                Log = new LogOnce(log),
            };
            calledWords = new CalledWords(files);
            DialogCommands.Add(new CommandTable(commands, () => played));
            ConsoleLines.Add(new CommandTable(consoleCommands, () => played));
        }

        public IDialogsRun Begin(Story story)
        {
            played = new DialogsRun(around, story);
            return played;
        }

        public IReadOnlyCollection<string> CalledWith(
            string file, IReadOnlyCollection<string> commands, int argument) =>
            calledWords.Of(file, commands, argument);

        public IReadOnlyList<IReadOnlyList<string>> CallsOf(string file, string command) =>
            calledWords.CallsOf(file, command);
    }
}
