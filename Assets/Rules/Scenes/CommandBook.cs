using System;
using System.Collections.Generic;
using Overdue.Cutscenes;

namespace Overdue.Scenes
{
    /// <summary>What the commands of scripts do, by their names.</summary>
    internal sealed class CommandBook
    {
        private readonly Dictionary<string, Action<ScriptRun, ICutsceneCommand>> commands =
            new Dictionary<string, Action<ScriptRun, ICutsceneCommand>>(StringComparer.OrdinalIgnoreCase);

        private readonly Casting casting;
        private readonly LogOnce log;

        public CommandBook(Casting casting, LogOnce log)
        {
            this.casting = casting;
            this.log = log;
        }

        /// <param name="command">Gets the script that has it.</param>
        public void Add(string name, Action<ScriptRun, ICutsceneCommand> command) => commands.Add(name, command);

        /// <summary>Adds one that does nothing while its actor has nobody.</summary>
        /// <param name="command">Gets the script, and how the actor has whom it has.</param>
        public void AddForSomebody(string name, Action<ScriptRun, Grip, ICutsceneCommand> command) =>
            Add(name, (run, asked) =>
            {
                if (casting.GripOf(run.Cast, asked.Actor) is Grip grip)
                {
                    command(run, grip, asked);
                }
            });

        /// <summary>Carries out a command. One that nobody has added is a line in the log.</summary>
        public void Run(ScriptRun run, ICutsceneCommand command)
        {
            if (commands.TryGetValue(command.Name, out Action<ScriptRun, ICutsceneCommand> known))
            {
                known(run, command);
            }
            else
            {
                log.Say($"Nobody carries out the command {command.Name} of scripts.");
            }
        }
    }
}
