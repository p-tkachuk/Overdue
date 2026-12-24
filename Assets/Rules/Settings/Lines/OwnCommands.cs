using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>The commands of this part, but for those of the buttons.</summary>
    internal sealed class OwnCommands
    {
        private readonly Variables variables;
        private readonly Aliases aliases;
        private readonly KeySets sets;
        private readonly ConfigFiles files;
        private readonly Action<string> log;
        private readonly Dictionary<string, Action<Line, LineRun>> commands;

        public OwnCommands(
            Variables variables, Aliases aliases, KeySets sets, ConfigFiles files, Action<string> log)
        {
            this.variables = variables;
            this.aliases = aliases;
            this.sets = sets;
            this.files = files;
            this.log = log;
            commands = new Dictionary<string, Action<Line, LineRun>>(StringComparer.OrdinalIgnoreCase)
            {
                { "set", Set },
                { "alias", Alias },
                { "exec", Exec },
                { "echo", (line, _) => log(line.TextFrom(0)) },
                { "bind", Bind },
                { "unbind", Unbind },
                { "unbindall", (_, run) => run.Keys.UnbindAll() },
                { "pushbind", PushBind },
                { "popbind", PopBind },
            };
        }

        /// <returns>Whether the line is for one of them.</returns>
        public bool TryRun(Line line, LineRun run)
        {
            bool isOurs = commands.TryGetValue(line.Name, out Action<Line, LineRun> command);
            command?.Invoke(line, run);
            return isOurs;
        }

        private void Set(Line line, LineRun run)
        {
            if (line.Count > 1)
            {
                variables.Set(line.Text(0), line.Text(1));
            }
        }

        private void Alias(Line line, LineRun run)
        {
            if (line.Count > 0)
            {
                aliases.Set(line.Text(0), line.TextFrom(1));
            }
        }

        private void Exec(Line line, LineRun run)
        {
            if (line.Count > 0 && files.TryRead(line.Text(0), out string lines))
            {
                run.Insert(line.Text(0), lines);
            }
        }

        private void Bind(Line line, LineRun run)
        {
            if (line.Count == 0)
            {
                return;
            }

            if (!KeyNames.TryFind(line.Text(0), out int key))
            {
                log($"There is no key {line.Text(0)} to bind.");
            }
            else if (line.Count > 1)
            {
                run.Keys.Bind(key, line.TextFrom(1));
            }
        }

        private void Unbind(Line line, LineRun run)
        {
            if (KeyNames.TryFind(line.Text(0), out int key))
            {
                run.Keys.Bind(key, string.Empty);
            }
        }

        private void PushBind(Line line, LineRun run)
        {
            if (!sets.Push())
            {
                log("There are no more sets of keys to put over the others.");
            }
        }

        private void PopBind(Line line, LineRun run)
        {
            if (!sets.Remove(sets.InUse))
            {
                log("The first set of keys cannot be taken away.");
            }
        }
    }
}
