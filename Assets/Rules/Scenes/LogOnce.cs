using System;
using System.Collections.Generic;

namespace Overdue.Scenes
{
    /// <summary>
    /// Writes lines into the log, each only once: a script that goes round has the same trouble again and again.
    /// </summary>
    internal sealed class LogOnce
    {
        private readonly Action<string> log;
        private readonly HashSet<string> said = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public LogOnce(Action<string> log)
        {
            this.log = log;
        }

        public void Say(string line)
        {
            if (said.Add(line))
            {
                log(line);
            }
        }
    }
}
