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
        /// keys, so that a dialog can send the leader too. But that counts only while somebody has him
        /// (<see cref="Holding.Things.Leader"/>): otherwise the keys move him, whatever he was sent to do.
        /// </summary>
        Walk,

        /// <summary>
        /// Ticks of the part Orders: a dialog has given him a speed, and he flies until something stops him.
        /// </summary>
        Flight,

        /// <summary>
        /// Nothing. The part Skills has him stay where he is, also in the air: he neither walks nor falls.
        /// </summary>
        Still,

        Talk,
        Battle,
        Scene,
    }
}
