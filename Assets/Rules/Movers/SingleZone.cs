using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A zone that goes off once, and is gone then.</summary>
    internal sealed class SingleZone : Zone
    {
        public SingleZone(Entity entity, Surroundings around)
            : base(entity, around)
        {
        }

        public override void Touch(Entity mover)
        {
            if (Around.IsLeader(mover))
            {
                LeaveAndGoOff(mover);
            }
        }

        public override void Use(Entity user) => LeaveAndGoOff(user);

        private void LeaveAndGoOff(Entity by)
        {
            Around.Roster.Remove(this);
            Around.Level.Remove(Entity);
            GoOff(by);
        }
    }
}
