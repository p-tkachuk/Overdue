namespace Overdue.Saves
{
    /// <summary>
    /// The numbers by which a save says how an entity moves (<see cref="NewPlaces.MOVES"/>), and what stops it on its
    /// way (<see cref="NewPlaces.STOPPED_BY"/>).
    /// </summary>
    internal static class SavedMoves
    {
        // How it moves.
        public const int NOT = 0;
        public const int AS_PUPPET = 1;
        public const int AS_BODY = 2;
        public const int AS_BUTTON = 3;

        /// <summary>For who comes along behind the leader, and for most who lead.</summary>
        public const int BEHIND_LEADER = 4;
        public const int AS_WALKER = 5;
        public const int AS_FLYER = 6;
        public const int AS_SPRITE = 8;
        public const int AS_FLOATER = 10;
        public const int AS_HOVERER = 11;
        public const int AS_ROLLER = 12;

        // What stops it. A button has the same as people have.
        public const int BY_NOTHING = 0;
        public const int AS_PEOPLE = 0x2030003;
        public const int AS_FLOATERS = 0x2030023;
        public const int AS_SPRITES = 0x2000003;
        public const int AS_SPARKS = 0x3;
    }
}
