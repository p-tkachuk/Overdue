using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A button, which goes in, sets something off, and comes out again.</summary>
    internal sealed class Button : Thing
    {
        private const string ORIGIN = "origin";
        private const string SPEED = "speed";
        private const string WAIT = "wait";
        private const double USUAL_LIP = 4;
        private const double USUAL_SPEED = 40;
        private const double USUAL_WAIT = 3;

        private readonly Surroundings around;
        private readonly Effect effect;
        private readonly bool heedsTouch;
        private readonly Vector3 home;
        private readonly Vector3 pressed;
        private readonly float speed;
        private readonly double wait;

        // Who pressed it last. A save does not have that.
        private Entity presser;

        public Button(Entity entity, Surroundings around)
            : base(entity)
        {
            this.around = around;
            effect = new Effect(entity, around);
            heedsTouch = Wording.TextOf(entity, Names.NAME).Length == 0;
            home = Wording.PlaceOf(entity, ORIGIN);
            Vector3 direction = Straight.DirectionOf(entity);
            pressed = home + direction * Straight.LengthOf(entity, direction, USUAL_LIP);
            speed = Pace.InATick(Wording.NumberOf(entity, SPEED, USUAL_SPEED));
            wait = Wording.NumberOf(entity, WAIT, USUAL_WAIT);
        }

        private Motion Motion => Entity.Mover;

        public override void Enter()
        {
            Entity.Mover ??= new Motion { Stage = Stage.Home };
            Entity.Take(Driver.Mover);
        }

        public override void Touch(Entity mover)
        {
            if (heedsTouch && around.IsLeader(mover))
            {
                Use(mover);
            }
        }

        public override void Use(Entity user)
        {
            if (Motion.Stage is Stage.Home or Stage.Returning)
            {
                Motion.Stage = Stage.Leaving;
                presser = user;
            }
        }

        public override void Tick()
        {
            if (Motion.Stage == Stage.Away && Motion.Due != 0 && around.Now >= Motion.Due)
            {
                Motion.Stage = Stage.Returning;
                Motion.Due = 0;
            }

            if (Motion.Stage is Stage.Leaving or Stage.Returning)
            {
                Move();
            }
        }

        private void Move()
        {
            var goal = new Pose(Motion.Stage == Stage.Leaving ? pressed : home, Entity.Angles);
            Pose next = Pose.Of(Entity).Toward(goal, speed, out bool isThere);

            // When the leader stops it, it tries again in the next tick.
            if (!around.Carriage.Move(new Step(Entity, next)) || !isThere)
            {
                return;
            }

            if (Motion.Stage == Stage.Returning)
            {
                Motion.Stage = Stage.Home;
                return;
            }

            Motion.Stage = Stage.Away;
            Motion.Due = wait < 0 ? 0 : around.Now + Pace.Ticks(wait);
            effect.SetOff(presser);
        }
    }
}
