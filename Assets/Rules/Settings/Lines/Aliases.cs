using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>Lines that have a name, whose case does not count.</summary>
    internal sealed class Aliases
    {
        private readonly Dictionary<string, string> lines =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public void Set(string name, string line) => lines[name] = line;

        public bool TryFind(string name, out string line) => lines.TryGetValue(name, out line);
    }
}
