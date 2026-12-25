namespace Overdue.Walks
{
    /// <summary>What is in somebody's way to his goal.</summary>
    internal enum Hindrance
    {
        None,

        /// <summary>A wall, and nobody who may be the reason why he does not get round it.</summary>
        Wall,

        /// <summary>Somebody ahead of him or beside him, but he goes on along a wall as if nobody were there.</summary>
        Somebody,

        /// <summary>Somebody out of whose way he goes.</summary>
        SomebodyToPass,
    }
}
