namespace Overdue.Saves
{
    /// <summary>
    /// Where the block about how somebody walks has what, behind its head, and what the numbers there mean. It is a row
    /// of numbers.
    /// </summary>
    internal static class WalkPlaces
    {
        public const int SIZE = 109 * Piece.NUMBER_SIZE;

        /// <summary>0 when nothing else in it means anything.</summary>
        public const int IS_USED = 0;

        /// <summary>That of the entity.</summary>
        public const int NUMBER = 1 * Piece.NUMBER_SIZE;

        public const int BITS = 2 * Piece.NUMBER_SIZE;

        /// <summary>
        /// One of <see cref="GOES_BY_ITSELF"/>, <see cref="FOLLOWS_PATH"/> and <see cref="FOLLOWS_LEADER"/>.
        /// </summary>
        public const int DOES = 3 * Piece.NUMBER_SIZE;

        /// <summary>The place of a corner in the table of them, see <see cref="SavedCorners"/>.</summary>
        public const int CORNER = 4 * Piece.NUMBER_SIZE;

        /// <summary>
        /// What a new block has beside, and nobody reads or writes again: his speed, half of it and what is made of it,
        /// and between these the same for everybody.
        /// </summary>
        public const int EASED_SPEED_IN_PARTS = 5 * Piece.NUMBER_SIZE;
        public const int HALF = 6 * Piece.NUMBER_SIZE;
        public const int WIDTH = 7 * Piece.NUMBER_SIZE;
        public const int WIDTH_AGAIN = 8 * Piece.NUMBER_SIZE;
        public const int EASED_SPEED = 9 * Piece.NUMBER_SIZE;
        public const int SHARE = 10 * Piece.NUMBER_SIZE;
        public const int SPEED = 11 * Piece.NUMBER_SIZE;
        public const int HALF_SPEED = 12 * Piece.NUMBER_SIZE;

        /// <summary>For a scavenger: the class of the things that he looks for, as a text with a 0 behind it.</summary>
        public const int LOOKS_FOR = 13 * Piece.NUMBER_SIZE;

        /// <summary>A byte.</summary>
        public const int IS_ON_WAY = 82 * Piece.NUMBER_SIZE;

        public const int PLACE_OF_CORNER = 86 * Piece.NUMBER_SIZE;
        public const int YAW = 90 * Piece.NUMBER_SIZE;
        public const int REACH = 92 * Piece.NUMBER_SIZE;
        public const int PLACE = 93 * Piece.NUMBER_SIZE;
        public const int UNTIL = 105 * Piece.NUMBER_SIZE;

        /// <summary>Until when he looks after the one with whom he has talked, in seconds of the level.</summary>
        public const int WATCHES_UNTIL = 106 * Piece.NUMBER_SIZE;

        /// <summary>The yaw to which he always comes back, a whole number.</summary>
        public const int YAW_AT_HOME = 107 * Piece.NUMBER_SIZE;

        /// <summary>The number of the one with whom he talks or has talked, or <see cref="NOBODY"/>.</summary>
        public const int WITH = 108 * Piece.NUMBER_SIZE;

        // For DOES.
        public const int GOES_BY_ITSELF = 0;
        public const int FOLLOWS_PATH = 1;
        public const int FOLLOWS_LEADER = 2;

        // For WITH.
        public const int NOBODY = 0;

        // For BITS.
        public const int WAITS = 0x4;
        public const int RUNS = 0x8;

        /// <summary>The player moves him.</summary>
        public const int IS_PLAYED = 0x40;

        public const int IS_SENT = 0x100;
        public const int TALKS = 0x200;

        /// <summary>He was told in a talk to stay as he is.</summary>
        public const int STAYS = 0x400;

        /// <summary>He turns: to the other one while he talks, and else to a yaw while he waits.</summary>
        public const int TURNS = 0x800;

        /// <summary>He turns back after a talk.</summary>
        public const int TURNS_BACK = 0x1000;

        /// <summary>He will stop where he goes: at a corner that has a wait, or at the end of an errand.</summary>
        public const int STOPS_AT_END = 0x2000;

        public const int TURNS_AT_END = 0x8000;
        public const int GOES_AFTER = 0x10000;

        /// <summary>He looks after the one with whom he has talked.</summary>
        public const int WATCHES = 0x200000;

        public const int HAS_WAY = 0x400000;
    }
}
