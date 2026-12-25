using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// A zone that goes off as the leader comes in, and not again before it has looked and found him gone.
    /// </summary>
    internal abstract class WalkInZone : Thing
    {
        private readonly long pause;

        /// <param name="pause">How many ticks there are from one look to the next.</param>
        protected WalkInZone(Entity entity, Surroundings around, long pause)
            : base(entity)
        {
            Around = around;
            this.pause = pause;
        }

        protected Surroundings Around { get; }

        /// <summary>Whether its words say what it is to do.</summary>
        protected abstract bool HasSense { get; }

        /// <summary>Whether it takes him for one who came in before, when he is in it as a new level begins.</summary>
        protected virtual bool HeedsWhoBeginsInIt => false;

        public override void Enter()
        {
            Entity.Mover ??= new Motion { HasFired = HeedsWhoBeginsInIt && Around.People.IsLeaderIn(Entity) };
            if (Entity.Mover.HasFired)
            {
                Entity.Take(Driver.Mover);
            }
        }

        public override void Touch(Entity mover)
        {
            if (Entity.Mover.HasFired || !HasSense || !Around.IsLeader(mover))
            {
                return;
            }

            Entity.Mover.HasFired = true;
            Entity.Mover.Due = Around.Now + pause;
            Entity.Take(Driver.Mover);
            GoOff();
        }

        /// <summary>It is asked only as long as he may be in it.</summary>
        public override void Tick()
        {
            if (Around.Now < Entity.Mover.Due)
            {
                return;
            }

            if (Around.People.IsLeaderIn(Entity))
            {
                Entity.Mover.Due = Around.Now + pause;
                return;
            }

            Entity.Mover.HasFired = false;
            Entity.Mover.Due = 0;
            Entity.LetGo(Driver.Mover);
        }

        protected abstract void GoOff();
    }
}
