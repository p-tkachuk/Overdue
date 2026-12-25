using System.Numerics;

namespace Overdue.Saves
{
    /// <summary>What a save says of how somebody walks: a row of numbers, of which these are known.</summary>
    internal readonly struct SavedWalk
    {
        private const int NUMBERS = 109;
        public const int SIZE = NUMBERS * Piece.NUMBER_SIZE;

        // Which number of the row it is.
        private const int IS_USED = 0;
        private const int BITS = 2;
        private const int DOES = 3;
        private const int CORNER = 4;
        private const int IS_ON_WAY = 82;
        private const int PLACE_OF_CORNER = 86;
        private const int YAW = 90;
        private const int REACH = 92;
        private const int PLACE = 93;
        private const int UNTIL = 105;

        // For DOES.
        private const int FOLLOWS_PATH = 1;
        private const int FOLLOWS_LEADER = 2;

        // For BITS.
        private const int WAITS = 0x4;
        private const int RUNS = 0x8;
        private const int IS_SENT = 0x100;
        private const int TURNS_WHILE_WAITING = 0x800;
        private const int TURNS_AT_END = 0x8000;
        private const int GOES_AFTER = 0x10000;
        private const int HAS_WAY = 0x400000;

        private readonly Piece row;

        /// <param name="row">Of <see cref="SIZE"/> at least.</param>
        public SavedWalk(Piece row)
        {
            this.row = row;
        }

        /// <summary>Whether all else means anything.</summary>
        public bool IsUsed => Whole(IS_USED) != 0;

        public bool FollowsPath => Whole(DOES) == FOLLOWS_PATH;

        public bool FollowsLeader => Whole(DOES) == FOLLOWS_LEADER;

        /// <summary>The corner to which one goes who follows a path, by its place in the table.</summary>
        public int Corner => Whole(CORNER);

        public bool IsRunning => Has(RUNS);

        public bool IsWaiting => Has(WAITS);

        /// <summary>When the wait is over, as a tick; 0 when that is not known.</summary>
        public long Until => SavedTime.TickOf(row.Number(UNTIL * Piece.NUMBER_SIZE));

        public bool TurnsWhileWaiting => Has(TURNS_WHILE_WAITING);

        /// <summary>To where one turns who turns.</summary>
        public float Yaw => row.Number(YAW * Piece.NUMBER_SIZE);

        /// <summary>Whether there is a turn to be made at the end of the way.</summary>
        public bool TurnsAtEnd => Has(TURNS_AT_END);

        /// <summary>Whether they are on a way that was found round what lies between.</summary>
        public bool IsOnWay => row.Byte(IS_ON_WAY * Piece.NUMBER_SIZE) != 0 && Has(HAS_WAY);

        /// <summary>Whether they go after somebody. The program does not read after whom.</summary>
        public bool GoesAfter => Has(GOES_AFTER);

        public bool IsSent => Has(IS_SENT);

        /// <summary>Where they are sent.</summary>
        public Vector3 Place => row.Three(PLACE * Piece.NUMBER_SIZE);

        /// <summary>How near they have to come.</summary>
        public float Reach => row.Number(REACH * Piece.NUMBER_SIZE);

        /// <summary>Where the corner is to which they go.</summary>
        public Vector3 PlaceOfCorner => row.Three(PLACE_OF_CORNER * Piece.NUMBER_SIZE);

        private int Whole(int index) => row.Whole(index * Piece.NUMBER_SIZE);

        private bool Has(int bit) => (Whole(BITS) & bit) != 0;
    }
}
