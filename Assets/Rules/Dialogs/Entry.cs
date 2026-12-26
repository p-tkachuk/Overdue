namespace Overdue.Dialogs
{
    /// <summary>What a file has under a number: a window or a switch.</summary>
    internal abstract class Entry
    {
        protected Entry(int number)
        {
            Number = number;
        }

        /// <summary>Its bank and its number in it as one, see <see cref="EntryNumbers"/>.</summary>
        public int Number { get; }
    }
}
