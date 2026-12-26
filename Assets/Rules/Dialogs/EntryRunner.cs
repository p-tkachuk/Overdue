using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>Runs entries: opens windows, and goes through the commands of switches.</summary>
    internal sealed class EntryRunner
    {
        private readonly Entries entries;
        private readonly Names names;
        private readonly Allowance allowance;
        private readonly CommandRunner commands;

        public EntryRunner(Surroundings around, Story story, Entries entries, DialogFiles files, Names names)
        {
            this.entries = entries;
            this.names = names;
            allowance = new Allowance(around.Log);
            Windows = new OpenWindows(around, story, entries, names, this);
            commands = new CommandRunner(around, files, names, this);
        }

        public OpenWindows Windows { get; }

        /// <summary>Begins a frame, in which as much can run as in any other.</summary>
        public void BeginFrame() => allowance.Renew();

        /// <returns>False when there is no such entry.</returns>
        public bool Run(int number)
        {
            if (!entries.Has(number))
            {
                return false;
            }

            if (allowance.TryEnter(number))
            {
                try
                {
                    RunWithJumps(number);
                }
                finally
                {
                    allowance.Leave();
                }
            }

            return true;
        }

        // A jump leaves nothing behind that would go on later, so one entry can follow another for as long as it likes.
        private void RunWithJumps(int number)
        {
            while (true)
            {
                Entry entry = entries.Find(number);
                if (entry is WindowEntry window)
                {
                    Windows.Open(window);
                    return;
                }

                int next = entry is SwitchEntry found
                    ? RunAll(found.Commands, number) ?? EntryNumbers.NONE : EntryNumbers.NONE;
                if (next == EntryNumbers.NONE || !allowance.TryStep(next))
                {
                    return;
                }

                number = next;
            }
        }

        /// <param name="entry">The number of the switch that they are in.</param>
        /// <returns>
        /// The entry to jump to, or <see cref="EntryNumbers.NONE"/> when the switch only ends; null when it goes on.
        /// </returns>
        private int? RunAll(IList<SwitchCommand> row, int entry)
        {
            for (int index = 0; index < row.Count; index++)
            {
                if (allowance.IsUsedUp)
                {
                    return EntryNumbers.NONE;
                }

                if (Run(row[index], entry) is int jump)
                {
                    return jump;
                }
            }

            return null;
        }

        private int? Run(SwitchCommand command, int entry)
        {
            switch (command.Kind)
            {
                case CommandKind.If when command.Expression != null:
                    return RunAll(
                        command.Expression.Number(names) != 0 ? command.Held : command.Otherwise, entry);
                case CommandKind.While when command.Expression != null:
                    return RunLoop(command, entry);
                case CommandKind.Goto when command.Text != null:
                    return EntryNumbers.Of(command.Text, names);
                default:
                    commands.Run(command);
                    return null;
            }
        }

        private int? RunLoop(SwitchCommand loop, int entry)
        {
            while (loop.Expression.Number(names) != 0)
            {
                if (!allowance.TryStep(entry))
                {
                    return EntryNumbers.NONE;
                }

                if (RunAll(loop.Held, entry) is int jump)
                {
                    return jump;
                }
            }

            return null;
        }
    }
}
