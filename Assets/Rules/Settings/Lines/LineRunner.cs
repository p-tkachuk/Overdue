using System;
using Overdue.Asking;

namespace Overdue.Settings
{
    /// <summary>Carries out lines: finds out what each one's first word means, and does it.</summary>
    internal sealed class LineRunner
    {
        private readonly OwnCommands ownCommands;
        private readonly Buttons buttons;
        private readonly ICommands commands;
        private readonly Aliases aliases;
        private readonly Variables variables;
        private readonly Action<string> log;

        // What is being carried out now; null when nothing is.
        private LineRun current;

        public LineRunner(
            OwnCommands ownCommands,
            Buttons buttons,
            ICommands commands,
            Aliases aliases,
            Variables variables,
            Action<string> log)
        {
            this.ownCommands = ownCommands;
            this.buttons = buttons;
            this.commands = commands;
            this.aliases = aliases;
            this.variables = variables;
            this.log = log;
        }

        public bool IsRunning => current != null;

        /// <summary>Carries out all lines, until there are none or one of them holds back the others.</summary>
        public void Run(LineRun run)
        {
            // A command can ask for a user's files, whose lines are carried out before it returns.
            LineRun outer = current;
            current = run;
            try
            {
                run.Begin();
                while (!run.IsHeldBack && run.Lines.TryTake(out Line line))
                {
                    CarryOut(line, run);
                }
            }
            finally
            {
                current = outer;
            }
        }

        /// <summary>Asked by a command: the lines behind it are held back.</summary>
        public void Wait() => current?.Wait();

        private void CarryOut(Line line, LineRun run)
        {
            try
            {
                if (ownCommands.TryRun(line, run) || buttons.TryRun(line))
                {
                    return;
                }

                if (commands.Has(line.Name))
                {
                    commands.Run(new Call(line, variables));
                }
                else if (aliases.TryFind(line.Name, out string lines))
                {
                    run.Insert(line.Name, lines);
                }
                else if (variables.Has(line.Name))
                {
                    RunVariable(line);
                }
                else
                {
                    // Nobody carries it out, and that is counted and logged there.
                    commands.Run(new Call(line, variables));
                }
            }
            catch (Exception trouble)
            {
                // Whatever another part's command does wrong, the game goes on.
                log($"{line.Name} went wrong: {trouble.Message}");
            }
        }

        private void RunVariable(Line line)
        {
            if (line.Count > 0)
            {
                variables.Set(line.Name, line.Text(0));
            }
            else
            {
                log($"{line.Name} is \"{variables.Text(line.Name)}\"");
            }
        }
    }
}
