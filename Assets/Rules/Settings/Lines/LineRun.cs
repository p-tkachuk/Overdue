using System;

namespace Overdue.Settings
{
    /// <summary>Lines that are carried out in one go, with all that they bring in.</summary>
    internal sealed class LineRun
    {
        // Far more than any file needs, and few enough to be over at once when they lead round in a circle.
        private const int MOST_INSERTED = 256;

        private readonly bool isHeedingWait;
        private readonly Action<string> log;
        private int inserted;

        /// <param name="keys">Which keys its lines bind.</param>
        /// <param name="isHeedingWait">Whether a command can hold back the lines behind it.</param>
        public LineRun(IKeyBinder keys, bool isHeedingWait, Action<string> log)
        {
            Keys = keys;
            this.isHeedingWait = isHeedingWait;
            this.log = log;
        }

        public IKeyBinder Keys { get; }

        public WaitingLines Lines { get; } = new WaitingLines();

        /// <summary>Whether the lines that are left have to wait for the next time.</summary>
        public bool IsHeldBack { get; private set; }

        /// <summary>Lines that were held back may be carried out now, and aliases and files count anew.</summary>
        public void Begin()
        {
            IsHeldBack = false;
            inserted = 0;
        }

        public void Wait() => IsHeldBack = isHeedingWait;

        /// <summary>
        /// Puts the lines of an alias or a file before all others. When there have been too many, they are dropped.
        /// </summary>
        /// <param name="name">What the log calls them.</param>
        public void Insert(string name, string lines)
        {
            if (inserted < MOST_INSERTED)
            {
                Lines.AddBefore(lines);
            }
            else if (inserted == MOST_INSERTED)
            {
                // Only the first one is logged. A circle can have hundreds of them.
                log($"{name} is left out, and so is all that follows: too many aliases and files at once. "
                    + "They may lead round in a circle.");
            }

            inserted++;
        }
    }
}
