using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>
    /// What those do in a level who walk by ticks. To be asked for one after the other, by their numbers.
    /// </summary>
    internal sealed class WalkMaker
    {
        // How far those keep from each other who follow the leader.
        private const float BEHIND = 96f;

        private readonly Level level;
        private readonly SavedCorners corners;
        private int followers;

        /// <param name="level">All its entities are there, and it has its leader.</param>
        public WalkMaker(Level level, SavedCorners corners)
        {
            this.level = level;
            this.corners = corners;
        }

        /// <param name="saved">Null when the save says nothing about it.</param>
        /// <returns>Null for one who does not walk like that.</returns>
        public WalkState Make(Entity entity, SavedWalk? saved)
        {
            if (!Walks(entity.Kind))
            {
                return null;
            }

            var walk = new WalkState();
            if (!(saved is SavedWalk from) || !from.IsUsed)
            {
                return walk;
            }

            walk.IsRunning = from.IsRunning;
            walk.IsOnWay = from.IsOnWay;
            walk.Errand = ErrandOf(from);
            if (from.IsWaiting && from.Until > level.Ticks)
            {
                walk.StandsUntil = from.Until;

                // A 0 there says nothing.
                walk.TurnsTo = from.TurnsWhileWaiting && from.Yaw != 0f ? from.Yaw : (float?)null;
            }

            if (from.FollowsPath)
            {
                walk.Corner = corners.NumberOf(from.Corner) is int number ? level.Find(number) : null;
                walk.TurnsBackTo = walk.Errand == null && from.TurnsAtEnd ? from.Yaw : (float?)null;
            }
            else if (from.FollowsLeader && level.Leader != null && entity != level.Leader)
            {
                followers++;
                walk.Follows = level.Leader;
                walk.Distance = followers * BEHIND;
            }

            return walk;
        }

        /// <summary>Whether one of a kind walks by ticks, on paths and on errands.</summary>
        /// <param name="kind">Null for none.</param>
        public static bool Walks(EntityKind kind) =>
            kind != null && (kind.Nature == Nature.Character || kind.Nature == Nature.Member
                || kind.Nature == Nature.Flyer);

        private static Errand ErrandOf(in SavedWalk from)
        {
            // On a way that was found, or at its end, where only the turn is left. For one who follows a path both are
            // about the way to the corner.
            bool isOnWayThere = !from.FollowsPath && from.IsOnWay;
            bool isThere = !from.FollowsPath && from.TurnsAtEnd;
            bool isSent = from.IsSent
                && (!from.FollowsPath || from.TurnsAtEnd || from.Place != from.PlaceOfCorner);
            if (from.GoesAfter || !(isSent || isOnWayThere || isThere))
            {
                return null;
            }

            bool turns = from.TurnsAtEnd || isOnWayThere;
            return new Errand
            {
                Place = from.Place,
                Reach = from.Reach,
                IsRunning = from.IsRunning,
                IsExact = turns,
                Yaw = turns ? from.Yaw : (float?)null,
                IsThere = !isSent && !isOnWayThere,
            };
        }
    }
}
