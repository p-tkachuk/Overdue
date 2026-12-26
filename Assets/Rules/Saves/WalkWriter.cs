using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what those do who walk by ticks. A save has one place for some things that somebody can have at once:
    /// then what he does first is written, and the rest is lost.
    /// </summary>
    internal sealed class WalkWriter
    {
        // All bits that are written anew. Nobody knows what the others say.
        private const int KNOWN_BITS = WalkPlaces.WAITS | WalkPlaces.RUNS | WalkPlaces.IS_SENT
            | WalkPlaces.STOPS_AT_END | WalkPlaces.TURNS_AT_END | WalkPlaces.GOES_AFTER | WalkPlaces.HAS_WAY;

        // The same direction as 0, which would say nothing.
        private const float WHOLE_TURN = 360f;

        private readonly Level level;
        private readonly SavedCorners corners;

        public WalkWriter(Level level, SavedCorners corners)
        {
            this.level = level;
            this.corners = corners;
        }

        /// <param name="isNewLeader">
        /// Whether the player leads him since the save was read. He is always written then: the first program does not
        /// live through one who leads and follows the leader.
        /// </param>
        public void Write(EntityChange change, bool isNewLeader)
        {
            WalkState now = change.Now.Walk;
            WalkState was = change.Was.Walk;
            if (change.Saved.Walk != null && now != null && was != null && (isNewLeader || !IsSame(now, was)))
            {
                Write(change, now);
            }
        }

        private void Write(EntityChange change, WalkState now)
        {
            Draft row = change.Walk;
            Errand errand = ErrandOf(now);
            int? corner = FollowsLeader(now) || now.Corner == null ? null : corners.PlaceOf(now.Corner.Number);
            int bits = now.IsRunning || (errand != null && errand.IsRunning) ? WalkPlaces.RUNS : 0;
            if (corner is int place)
            {
                row.Whole(WalkPlaces.CORNER, place);
                row.Three(WalkPlaces.PLACE_OF_CORNER, now.Corner.Place);
            }

            if (errand != null)
            {
                bits |= BitsOf(errand, now.IsOnWay && corner == null);
                row.Number(WalkPlaces.REACH, errand.Reach);
                row.Three(WalkPlaces.PLACE, errand.Place);
            }
            else if (corner != null)
            {
                bits |= BitsOnPath(now);
            }

            float? yaw = YawAtEnd(change.Now, errand, corner != null, bits);
            bool turns = false;
            if (Waits(now))
            {
                bits |= WalkPlaces.WAITS;
                row.Number(WalkPlaces.UNTIL, SavedTime.Of(now.StandsUntil));
                if (yaw == null && now.TurnsTo is float turnsTo)
                {
                    turns = true;
                    yaw = turnsTo == 0f ? WHOLE_TURN : turnsTo;
                }
            }

            row.Bits(WalkPlaces.BITS, KNOWN_BITS, false);
            row.Bits(WalkPlaces.BITS, bits, true);
            if (change.Now.Talk?.IsTalking != true)
            {
                // While he talks this one is about that, see the TalkWriter.
                row.Bits(WalkPlaces.BITS, WalkPlaces.TURNS, turns);
            }

            row.Whole(WalkPlaces.DOES, FollowsLeader(now) ? WalkPlaces.FOLLOWS_LEADER
                : corner != null ? WalkPlaces.FOLLOWS_PATH : WalkPlaces.GOES_BY_ITSELF);

            // The first program does not live through one of the two without the other.
            row.Byte(WalkPlaces.IS_ON_WAY, (bits & WalkPlaces.HAS_WAY) != 0 ? 1 : 0);
            if (yaw is float known)
            {
                row.Number(WalkPlaces.YAW, known);
            }
        }

        private static int BitsOf(Errand errand, bool isOnWay)
        {
            if (errand.IsThere)
            {
                return WalkPlaces.TURNS_AT_END;
            }

            if (isOnWay)
            {
                return WalkPlaces.HAS_WAY;
            }

            return WalkPlaces.IS_SENT | WalkPlaces.STOPS_AT_END | (errand.IsExact ? WalkPlaces.TURNS_AT_END : 0);
        }

        private static int BitsOnPath(WalkState now)
        {
            bool stops = LeadingNumber.Of(now.Corner.Words.Find(WordKeys.WAIT)) != 0;
            return (stops ? WalkPlaces.STOPS_AT_END : 0) | (now.IsOnWay ? WalkPlaces.HAS_WAY : 0)
                | (now.TurnsBackTo != null ? WalkPlaces.TURNS_AT_END : 0);
        }

        // The yaw to which he turns when he is there; null when there is none that has to be written.
        private static float? YawAtEnd(Entity walker, Errand errand, bool hasPath, int bits)
        {
            if (errand == null)
            {
                return hasPath ? walker.Walk.TurnsBackTo : null;
            }

            // With one of these a yaw is read. Who has none keeps his own.
            bool isRead = (bits & (WalkPlaces.TURNS_AT_END | WalkPlaces.HAS_WAY)) != 0;
            return errand.Yaw ?? (isRead ? walker.Angles.Y : (float?)null);
        }

        private bool IsSame(WalkState now, WalkState was) =>
            now.Corner == was.Corner && now.IsRunning == was.IsRunning && now.IsOnWay == was.IsOnWay
            && now.TurnsBackTo == was.TurnsBackTo && FollowsLeader(now) == FollowsLeader(was)
            && Waits(now) == Waits(was)
            && (!Waits(now) || (now.StandsUntil == was.StandsUntil && now.TurnsTo == was.TurnsTo))
            && IsSame(ErrandOf(now), ErrandOf(was));

        private static bool IsSame(Errand now, Errand was)
        {
            if (now == null || was == null)
            {
                return now == was;
            }

            return now.Place == was.Place && now.Reach == was.Reach && now.IsExact == was.IsExact && now.Yaw == was.Yaw
                && now.IsRunning == was.IsRunning && now.IsThere == was.IsThere;
        }

        /// <summary>Whether somebody has a wait that is not over yet.</summary>
        public static bool Waits(WalkState walk, Level level) => walk.StandsUntil > level.Ticks;

        private bool Waits(WalkState walk) => Waits(walk, level);

        /// <summary>Whether somebody follows the leader of his level, and not anybody else.</summary>
        public static bool FollowsLeader(WalkState walk, Level level) =>
            walk.Follows != null && walk.Follows == level.Leader;

        private bool FollowsLeader(WalkState walk) => FollowsLeader(walk, level);

        // To go after somebody has no place in a save.
        private static Errand ErrandOf(WalkState walk) => walk.Errand?.After == null ? walk.Errand : null;
    }
}
