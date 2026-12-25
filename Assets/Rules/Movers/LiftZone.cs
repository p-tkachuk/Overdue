using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Where the leader has to be for a lift to come or to stay.</summary>
    internal sealed class LiftZone : Thing
    {
        private readonly Surroundings around;
        private readonly Lift lift;

        public LiftZone(Entity entity, Lift lift, Surroundings around)
            : base(entity)
        {
            this.lift = lift;
            this.around = around;
        }

        public override void Touch(Entity mover)
        {
            if (around.IsLeader(mover))
            {
                lift.Heed();
            }
        }
    }
}
