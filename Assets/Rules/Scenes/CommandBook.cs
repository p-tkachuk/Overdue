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

        private readonly LogOnce log;

        public CommandBook(LogOnce log)
        {
            this.log = log;
        }

        /// <param name="command">Gets the script that has it.</param>
        public void Add(string name, Action<ScriptRun, ICutsceneCommand> command) => commands.Add(name, command);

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
