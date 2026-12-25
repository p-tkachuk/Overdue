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

        public const int BITS = 2 * Piece.NUMBER_SIZE;

        /// <summary>
        /// One of <see cref="GOES_BY_ITSELF"/>, <see cref="FOLLOWS_PATH"/> and <see cref="FOLLOWS_LEADER"/>.
        /// </summary>
        public const int DOES = 3 * Piece.NUMBER_SIZE;

        /// <summary>The place of a corner in the table of them, see <see cref="SavedCorners"/>.</summary>
        public const int CORNER = 4 * Piece.NUMBER_SIZE;

        /// <summary>A byte.</summary>
        public const int IS_ON_WAY = 82 * Piece.NUMBER_SIZE;

        public const int PLACE_OF_CORNER = 86 * Piece.NUMBER_SIZE;
        public const int YAW = 90 * Piece.NUMBER_SIZE;
        public const int REACH = 92 * Piece.NUMBER_SIZE;
        public const int PLACE = 93 * Piece.NUMBER_SIZE;
        public const int UNTIL = 105 * Piece.NUMBER_SIZE;

        // For DOES.
        public const int GOES_BY_ITSELF = 0;
        public const int FOLLOWS_PATH = 1;
        public const int FOLLOWS_LEADER = 2;

        // For BITS.
        public const int WAITS = 0x4;
        public const int RUNS = 0x8;

        /// <summary>The player moves him.</summary>
        public const int IS_PLAYED = 0x40;

        public const int IS_SENT = 0x100;
        public const int TURNS_WHILE_WAITING = 0x800;

        /// <summary>He will stop where he goes: at a corner that has a wait, or at the end of an errand.</summary>
        public const int STOPS_AT_END = 0x2000;

        public const int TURNS_AT_END = 0x8000;
        public const int GOES_AFTER = 0x10000;
        public const int HAS_WAY = 0x400000;
    }
}
