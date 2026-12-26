using System;
using Overdue.Asking;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Adds commands to a table, which work on the story that is played. Before there is one they do nothing, and no
    /// more do they with too few arguments.
    /// </summary>
    internal sealed class CommandTable
    {
        private readonly ICommands commands;
        private readonly Func<DialogsRun> played;

        /// <param name="played">Gives null before the first story.</param>
        public CommandTable(ICommands commands, Func<DialogsRun> played)
        {
            this.commands = commands;
            this.played = played;
        }

        /// <param name="least">How many arguments it needs.</param>
        public void Add(string name, int least, Action<DialogsRun, ICall> command) => commands.Add(name, call =>
        {
            if (played() is DialogsRun run && call.Count >= least)
            {
                command(run, call);
            }
        });
    }
}
