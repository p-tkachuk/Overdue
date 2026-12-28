using System;

namespace Overdue.Battles
{
    /// <summary>
    /// Tells others what has happened in a battle: its course, and who waits for the end of something. Nobody is told
    /// of anything any more once the battle is decided.
    /// </summary>
    internal sealed class SpellReports
    {
        private const string HIT_KEY = "event_shot";

        private readonly ICourse course;
        private bool isStopped;

        public SpellReports(ICourse course) => this.course = course;

        /// <summary>
        /// Whether another battle has begun. What still plays of this one comes to its end, but nothing is done then.
        /// </summary>
        public bool IsForgotten { get; private set; }

        /// <summary>
        /// Runs what a spot has for somebody who is hit there. The battle can be decided by that.
        /// </summary>
        /// <param name="spot">Null for somebody who has none.</param>
        public void TellHit(Spot spot)
        {
            if (!isStopped && spot != null)
            {
                course.Tell(spot.Block, HIT_KEY);
            }
        }

        /// <summary>Something is over, and who waits for it goes on.</summary>
        public void Finish(Action then)
        {
            if (!isStopped)
            {
                then();
            }
        }

        /// <summary>The battle is decided.</summary>
        public void Stop() => isStopped = true;

        public void Forget() => IsForgotten = isStopped = true;
    }
}
