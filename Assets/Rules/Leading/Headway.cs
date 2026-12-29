using System.Numerics;
using Overdue.Levels;

namespace Overdue.Leading
{
    /// <summary>How far the leader has come since the last tick began, whatever moved him.</summary>
    internal sealed class Headway
    {
        private readonly Level level;

        // Who led in the frame before, and where he was then.
        private Entity leader;
        private Vector3 last;

        // The tick that this is counted in, and where he was as it began.
        private long tick;
        private Vector3 begin;

        public Headway(Level level)
        {
            this.level = level;
        }

        /// <summary>In units, as the crow flies.</summary>
        public float Length => leader == null ? 0f : Vector3.Distance(begin, last);

        /// <summary>To be asked in every frame, once he has gone in it.</summary>
        public void Update()
        {
            Entity him = level.Leader;
            if (him != leader)
            {
                // Another one has not gone anywhere because he stands elsewhere.
                leader = him;
                begin = him?.Place ?? Vector3.Zero;
            }
            else if (level.Ticks != tick)
            {
                begin = last;
            }

            tick = level.Ticks;
            last = him?.Place ?? Vector3.Zero;
        }
    }
}
