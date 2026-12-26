using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>An entry of the dialogs that waits until a count of somebody has gone up.</summary>
    internal sealed class WaitingEntry
    {
        /// <param name="count">How the count stood when the entry was given.</param>
        public WaitingEntry(Entity who, string entry, int count)
        {
            Who = who;
            Entry = entry;
            Count = count;
        }

        public Entity Who { get; }

        public string Entry { get; }

        public int Count { get; }
    }
}
