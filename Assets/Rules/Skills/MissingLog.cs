using System;
using System.Collections.Generic;

namespace Overdue.Skills
{
    /// <summary>Logs what the lines of a level's dialogs ask for and is not there, each once.</summary>
    internal sealed class MissingLog
    {
        private readonly HashSet<string> logged = new HashSet<string>();
        private readonly Action<string> log;

        public MissingLog(Action<string> log)
        {
            this.log = log;
        }

        /// <param name="missing">What the command does not find, such as "entity 7".</param>
        public void Add(string command, string missing)
        {
            string line = $"{command}: there is no {missing}.";
            if (logged.Add(line))
            {
                log(line);
            }
        }
    }
}
