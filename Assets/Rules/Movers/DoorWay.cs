using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>The way of a door, from its home to the other end.</summary>
    internal abstract class DoorWay
    {
        // Home is the end that would be the other one.
        private const int IS_THE_OTHER_WAY_ROUND = 1;

        protected DoorWay(Entity door)
        {
            Door = door;
            IsReversed = Wording.HasFlag(door, IS_THE_OTHER_WAY_ROUND);
        }

        /// <summary>How far it is, in units or degrees.</summary>
        public abstract float Length { get; }

        public abstract Pose Home { get; }

        public abstract Pose Away { get; }

        protected Entity Door { get; }

        protected bool IsReversed { get; }

        /// <summary>The door is new in the level.</summary>
        public virtual void Begin()
        {
        }

        /// <summary>The door opens, and some decide by that to which side they go.</summary>
        public virtual void SetOut()
        {
        }

        /// <summary>The box of the map in which nobody may be when it shuts.</summary>
        public abstract (Vector3 Lowest, Vector3 Highest) FindSpace();
    }
}
