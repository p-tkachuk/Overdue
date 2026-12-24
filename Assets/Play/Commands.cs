using System;
using System.Collections.Generic;
using Overdue.Asking;

namespace Overdue.Play
{
    /// <summary>One table of the commands that the game's data calls by name.</summary>
    internal sealed class Commands : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, int> unknown =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly Action<string> log;

        public Commands(Action<string> log)
        {
            this.log = log;
        }

        /// <summary>The names that were called and that nobody had added, with how often.</summary>
        public IReadOnlyDictionary<string, int> Unknown => unknown;

        /// <exception cref="ArgumentException">Another part has added the name.</exception>
        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            if (known.TryGetValue(call.Name, out Action<ICall> command))
            {
                command(call);
                return true;
            }

            unknown.TryGetValue(call.Name, out int times);
            unknown[call.Name] = times + 1;
            if (times == 0)
            {
                log($"Nobody carries out \"{call.Name}\".");
            }

            return false;
        }
    }
}
