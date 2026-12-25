using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>Has people use the doors that are in their way.</summary>
    internal sealed class Doors
    {
        // How long he stands before a door that he has used.
        private const int TICKS_TO_STAND = 10;

        private readonly Level level;
        private readonly IMoversRun movers;

        public Doors(Level level, IMoversRun movers)
        {
            this.level = level;
            this.movers = movers;
        }

        /// <summary>
        /// Uses the door that kept him from a step, if it opens for everybody, and has him wait for it. One who has no
        /// record goes nowhere, and has nothing to wait for. Anything can have happened to him after that.
        /// </summary>
        /// <param name="door">Null for none.</param>
        public bool TryUse(Entity who, Entity door)
        {
            if (door == null || !Barriers.IsDoorForAll(door))
            {
                return false;
            }

            if (who.Walk != null)
            {
                who.Walk.DoorUntil = level.Ticks + TICKS_TO_STAND;
            }

            movers.Use(door, who);
            return true;
        }

        /// <summary>
        /// The same for a step on his way. An open door he does not use: that would only keep it where it is.
        /// </summary>
        public bool TryUseShut(Entity who, Entity door) => !Barriers.IsOpenDoor(door) && TryUse(who, door);
    }
}
