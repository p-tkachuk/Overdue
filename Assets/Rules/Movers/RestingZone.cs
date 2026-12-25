using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A zone that goes off again and again, and rests in between.</summary>
    internal sealed class RestingZone : Zone
    {
        private const string WAIT = "wait";
        private const double USUAL_WAIT = 0.2;
        private const int FOR_OTHERS = 1;
        private const int NOT_FOR_THE_LEADER = 2;
        private const int SLEEPS_AT_FIRST = 4;

        private readonly bool isForOthers;
        private readonly bool isForLeader;
        private readonly bool sleepsAtFirst;
        private readonly long rest;

        public RestingZone(Entity entity, Surroundings around)
            : base(entity, around)
        {
            isForOthers = Wording.HasFlag(entity, FOR_OTHERS);
            isForLeader = !Wording.HasFlag(entity, NOT_FOR_THE_LEADER);
            sleepsAtFirst = Wording.HasFlag(entity, SLEEPS_AT_FIRST);
            rest = Pace.Ticks(Wording.NumberOf(entity, WAIT, USUAL_WAIT));
        }

        private bool IsAsleep => sleepsAtFirst && Entity.Stops == Stops.Nothing;

        // It needs no tick for that: whoever comes looks whether the rest is over.
        private bool IsResting => Around.Now < Entity.Mover.Due;

        public override void Enter() => Entity.Mover ??= new Motion();

        public override void Touch(Entity mover)
        {
            if (!IsResting && !IsAsleep && IsFor(mover))
            {
                RestAndGoOff(mover);
            }
        }

        public override void Use(Entity user)
        {
            if (IsAsleep)
            {
                Entity.Stops = Stops.Zone;
            }
            else if (!IsResting)
            {
                RestAndGoOff(user);
            }
        }

        private bool IsFor(Entity mover) =>
            Around.IsLeader(mover) ? isForLeader : isForOthers && People.IsOnFoot(mover);

        private void RestAndGoOff(Entity by)
        {
            Entity.Mover.Due = Around.Now + rest;
            GoOff(by);
        }
    }
}
