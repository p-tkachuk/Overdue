using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>
    /// What a run keeps about somebody beside the record. None of it is in a save: it is worked out again, or he goes
    /// on well without it.
    /// </summary>
    internal sealed class Notes
    {
        /// <summary>
        /// The tick in which he was asked for last; null for never. If that is not the last one, somebody else has
        /// driven him since.
        /// </summary>
        public long? LastTick { get; set; }

        /// <summary>
        /// His way to the goal that he has now, to notice when he goes to and fro. Without it he only does so for a
        /// little longer.
        /// </summary>
        public Trail Trail { get; } = new Trail();

        /// <summary>How long he has been held up on the way to his corner, or to the place of his errand.</summary>
        public Delay Delay { get; } = new Delay();

        /// <summary>
        /// How much he bears aside for the others ahead of him; nothing when his last step was not refused.
        /// </summary>
        public Vector2 Aside { get; set; }

        /// <summary>
        /// Whether he counts as being at his goal, however far off it is: he has been put there or beside it, or can
        /// come no nearer.
        /// </summary>
        public bool IsThere { get; set; }

        /// <summary>
        /// The way through a net on which he is. It is null too when the record says that he is on one, and it has to
        /// be found again.
        /// </summary>
        public Way Way { get; set; }

        /// <summary>Whether his errand is new, and he has had no tick for it yet.</summary>
        public bool IsSettingOut { get; set; }

        /// <summary>For so many ticks the player has walked him while he had something to do. It waits so long.</summary>
        public int Rested { get; set; }

        /// <summary>Whether he has not yet been put behind the one whom he follows.</summary>
        public bool IsToBePut { get; set; } = true;

        /// <summary>
        /// The tick in which he last made a step by himself, also one that was refused, or was to turn, also when he faced
        /// that way already; null for never. The player's keys do not count.
        /// </summary>
        public long? WentIn { get; set; }

        /// <summary>
        /// That tick of the one whom he follows, once he has gone after him for it; null for none yet.
        /// </summary>
        public long? WentAfter { get; set; }

        /// <summary>He has another goal from now on.</summary>
        public void ForgetGoal()
        {
            Trail.Forget();
            Delay.Forget();
            IsThere = false;
        }
    }
}
