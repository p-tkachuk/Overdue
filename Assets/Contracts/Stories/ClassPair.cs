namespace Overdue.Stories
{
    /// <summary>
    /// What a dialog wants to hear of: that somebody of one class meets somebody of another. Then an entry of it runs.
    /// The map itself has a class too, "worldspawn". Held by <see cref="Story.Pairs"/>.
    /// </summary>
    public sealed class ClassPair
    {
        public ClassPair(string first, string second, string entry)
        {
            First = first;
            Second = second;
            Entry = entry;
        }

        /// <summary>The name of a class, in any case.</summary>
        public string First { get; }

        public string Second { get; }

        /// <summary>As the dialog writes it, such as "40:1250".</summary>
        public string Entry { get; }
    }
}
