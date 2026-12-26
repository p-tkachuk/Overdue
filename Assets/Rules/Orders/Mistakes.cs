using System;
using System.Collections.Generic;
using Overdue.Asking;

namespace Overdue.Orders
{
    /// <summary>
    /// Logs what a dialog gets wrong, each line once in a level: some dialogs try the same again in every frame.
    /// </summary>
    internal sealed class Mistakes
    {
        private readonly Action<string> log;
        private readonly HashSet<string> told = new HashSet<string>();

        public Mistakes(Action<string> log) => this.log = log;

        /// <param name="what">What the command did not do, with the name behind it.</param>
        public void Tell(ICall call, string what, string name)
        {
            string line = $"{call.Name} {what} \"{name}\".";
            if (told.Add(line))
            {
                log(line);
            }
        }
    }
}
