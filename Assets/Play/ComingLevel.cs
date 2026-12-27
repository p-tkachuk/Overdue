using System;
using System.Threading.Tasks;
using Overdue.Levels;

namespace Overdue.Play
{
    /// <summary>A level on its way: its record is made on another thread, while frames go on.</summary>
    internal sealed class ComingLevel
    {
        private readonly Task<Level> making;

        /// <param name="isNew">Whether nobody has been in it yet. False for one of a save.</param>
        /// <param name="entry">The entry of the dialogs with which a save goes on; null for none.</param>
        public ComingLevel(Func<Level> make, bool isNew, string entry)
        {
            making = Task.Run(make);
            IsNew = isNew;
            Entry = entry;
        }

        public bool IsNew { get; }

        public string Entry { get; }

        /// <summary>Whether it has been made, or cannot be.</summary>
        public bool IsDone => making.IsCompleted;

        public bool HasFailed => making.IsCompleted && !making.IsCompletedSuccessfully;

        /// <summary>The level once it is done. Throws what went wrong when it has failed.</summary>
        public Level Level => making.GetAwaiter().GetResult();
    }
}
