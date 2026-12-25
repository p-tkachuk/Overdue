namespace Overdue.Levels
{
    /// <summary>What can drive an entity. Of several that have taken it, the last one in this list does.</summary>
    public enum Driver
    {
        Nobody,
        Mover,

        /// <summary>The player's keys, for the one who leads.</summary>
        Keys,

        /// <summary>
        /// Ticks of the part Walks: a path of the map's, or an errand on which somebody was sent. It comes after the
        /// keys, so that a dialog can send the leader too.
        /// </summary>
        Walk,

        Talk,
        Battle,
        Scene,
    }
}
