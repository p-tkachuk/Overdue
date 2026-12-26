using System.Numerics;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Talks
{
    /// <summary>
    /// Whether the player wants his own view again: because he walks the leader, or because he pushes the mouse against
    /// an edge of the screen.
    /// </summary>
    internal sealed class ViewWish
    {
        // Who gets further than that within a tick walks.
        private const float CREEP = 2f;

        // So many times on end he has to push.
        private const int PUSHES = 4;

        private const float RIGHT_EDGE = 639f;
        private const float LOWER_EDGE = 479f;

        private readonly Level level;
        private readonly Pointer pointer;

        // Who led when he was looked at last, where he was in the first frame of the tick, and which tick that was.
        private Entity leader;
        private Vector3 place;
        private long tick;

        private int pushes;

        /// <param name="level">As it is entered: until the first frame the leader's place of now counts.</param>
        public ViewWish(Level level, Pointer pointer)
        {
            this.level = level;
            this.pointer = pointer;
            Remember();
        }

        /// <summary>To be asked as every frame begins, whoever has the view.</summary>
        public void BeginFrame()
        {
            if (level.Ticks != tick)
            {
                Remember();
            }

            CountFromNewLeader();
        }

        /// <summary>The view is taken: he has to push anew.</summary>
        public void ForgetPushes() => pushes = 0;

        /// <summary>
        /// Whether he wants it in this step. To be asked in each one in which he could have it: it counts how often he
        /// pushes the mouse.
        /// </summary>
        public bool IsThere()
        {
            CountFromNewLeader();
            pushes = IsPushing() ? pushes + 1 : 0;
            return pushes >= PUSHES || (leader != null && Vector3.Distance(leader.Place, place) > CREEP);
        }

        private bool IsPushing()
        {
            Vector2 at = pointer.Place;
            Vector2 step = pointer.Step;
            return (step.X > 0f && at.X >= RIGHT_EDGE) || (step.X < 0f && at.X <= 0f)
                || (step.Y > 0f && at.Y >= LOWER_EDGE) || (step.Y < 0f && at.Y <= 0f);
        }

        // Another one has not walked because he stands elsewhere.
        private void CountFromNewLeader()
        {
            if (level.Leader != leader)
            {
                leader = level.Leader;
                place = leader?.Place ?? Vector3.Zero;
            }
        }

        private void Remember()
        {
            tick = level.Ticks;
            leader = level.Leader;
            place = leader?.Place ?? Vector3.Zero;
        }
    }
}
