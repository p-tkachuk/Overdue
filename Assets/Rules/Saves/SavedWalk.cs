using System.Numerics;

namespace Overdue.Saves
{
    /// <summary>What a save says of how somebody walks.</summary>
    internal readonly struct SavedWalk
    {
        private readonly Piece row;

        /// <param name="row">Of <see cref="WalkPlaces.SIZE"/> at least.</param>
        public SavedWalk(Piece row)
        {
            this.row = row;
        }

        /// <summary>Whether all else means anything.</summary>
        public bool IsUsed => row.Whole(WalkPlaces.IS_USED) != 0;

        public bool FollowsPath => row.Whole(WalkPlaces.DOES) == WalkPlaces.FOLLOWS_PATH;

        public bool FollowsLeader => row.Whole(WalkPlaces.DOES) == WalkPlaces.FOLLOWS_LEADER;

        /// <summary>The corner to which one goes who follows a path, by its place in the table.</summary>
        public int Corner => row.Whole(WalkPlaces.CORNER);

        public bool IsRunning => Has(WalkPlaces.RUNS);

        public bool IsWaiting => Has(WalkPlaces.WAITS);

        /// <summary>When the wait is over, as a tick; 0 when that is not known.</summary>
        public long Until => SavedTime.TickOf(row.Number(WalkPlaces.UNTIL));

        public bool TurnsWhileWaiting => Has(WalkPlaces.TURNS_WHILE_WAITING);

        /// <summary>To where one turns who turns.</summary>
        public float Yaw => row.Number(WalkPlaces.YAW);

        /// <summary>Whether there is a turn to be made at the end of the way.</summary>
        public bool TurnsAtEnd => Has(WalkPlaces.TURNS_AT_END);

        /// <summary>Whether they are on a way that was found round what lies between.</summary>
        public bool IsOnWay => row.Byte(WalkPlaces.IS_ON_WAY) != 0 && Has(WalkPlaces.HAS_WAY);

        /// <summary>Whether they go after somebody. The program does not read after whom.</summary>
        public bool GoesAfter => Has(WalkPlaces.GOES_AFTER);

        public bool IsSent => Has(WalkPlaces.IS_SENT);

        /// <summary>Where they are sent.</summary>
        public Vector3 Place => row.Three(WalkPlaces.PLACE);

        /// <summary>How near they have to come.</summary>
        public float Reach => row.Number(WalkPlaces.REACH);

        /// <summary>Where the corner is to which they go.</summary>
        public Vector3 PlaceOfCorner => row.Three(WalkPlaces.PLACE_OF_CORNER);

        private bool Has(int bit) => (row.Whole(WalkPlaces.BITS) & bit) != 0;
    }
}
