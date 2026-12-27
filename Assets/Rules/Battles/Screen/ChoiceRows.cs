namespace Overdue.Battles
{
    /// <summary>
    /// A kind of list: which rows it has for whom, what is said of them, and what comes of taking one.
    /// </summary>
    internal abstract class ChoiceRows
    {
        protected ChoiceRows(ChoiceWords words) => Words = words;

        protected ChoiceWords Words { get; }

        /// <summary>What the bars show while such a list is up.</summary>
        public virtual ChoiceCost Cost => default;

        /// <summary>The list of somebody as it is now; null for none.</summary>
        public abstract ChoiceList ListOf(Fighter one);

        /// <summary>Sees to what is dim, for a kind of list where that changes while it is up.</summary>
        public virtual void Follow(Fighter user)
        {
        }

        /// <summary>
        /// Says something of where the player points, while the list is up. Nothing while he stays at a row, whatever
        /// has become of it.
        /// </summary>
        /// <param name="place">
        /// The row, from 0; below 0 when he points at the list but at none of its rows, and null for elsewhere.
        /// </param>
        public void Point(Fighter user, int? place)
        {
            ChoiceList list = ListOf(user);
            if (place >= 0 && place == list.Known)
            {
                return;
            }

            if (place is int row && row >= 0 && HasRow(user, row))
            {
                list.Known = row;
                SayRow(user, row);
            }
            else if (place != null || list.Known != ChoiceList.NONE)
            {
                list.Known = ChoiceList.NONE;
                SayNone(user);
            }
            else
            {
                return;
            }

            Words.Show();
        }

        /// <summary>A row is taken, or a number is pressed for which there need not be one.</summary>
        /// <param name="place">From 0.</param>
        /// <returns>What is to be aimed now; null when the player goes on with a list.</returns>
        public abstract ChoicePlanOfList Take(Fighter user, int place);

        /// <summary>Whether anything can be said of a row at which he points.</summary>
        protected virtual bool HasRow(Fighter user, int row) => true;

        protected abstract void SayRow(Fighter user, int row);

        protected abstract void SayNone(Fighter user);
    }
}
