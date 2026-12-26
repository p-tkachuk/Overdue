using System;
using System.Collections.Generic;

namespace Overdue.Dialogs
{
    /// <summary>Writes lines into the log, each only once however often it is said.</summary>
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
