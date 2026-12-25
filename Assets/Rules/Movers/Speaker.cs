using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>A sound that is heard once with each use, or that goes on and on and is switched.</summary>
    internal sealed class Speaker : Thing
    {
        private const string NOISE = "noise";
        private const string WAIT = "wait";
        private const int IS_ON_AT_FIRST = 1;
        private const int IS_OFF_AT_FIRST = 2;

        private readonly IMachine machine;
        private readonly string noise;
        private readonly bool goesOn;
        private readonly bool hasPauses;

        public Speaker(Entity entity, Surroundings around)
            : base(entity)
        {
            machine = around.Machine;
            noise = Wording.TextOf(entity, NOISE);
            goesOn = Wording.HasFlag(entity, IS_ON_AT_FIRST | IS_OFF_AT_FIRST);
            hasPauses = Wording.NumberOf(entity, WAIT) != 0;
        }

        public override void Enter()
        {
            if (goesOn)
            {
                Entity.Mover ??= new Motion { IsOn = Wording.HasFlag(Entity, IS_ON_AT_FIRST) };
            }
        }

        public override void Use(Entity user)
        {
            if (goesOn)
            {
                Switch();
            }
            else if (noise.Length > 0)
            {
                machine.Play(new SoundCue(noise, Entity));
            }
        }

        private void Switch()
        {
            Entity.Mover.IsOn = !Entity.Mover.IsOn;

            // One with pauses is heard by whoever plays the sounds, as long as it is on.
            if (!hasPauses)
            {
                Entity.Hum = Entity.Mover.IsOn && noise.Length > 0 ? noise : null;
            }
        }
    }
}
