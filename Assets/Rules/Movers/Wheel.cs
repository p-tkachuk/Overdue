using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A body that turns about its place without an end while it is on.</summary>
    internal sealed class Wheel : Thing
    {
        private const string SPEED = "speed";
        private const int IS_ON_AT_FIRST = 1;
        private const int OTHER_WAY = 2;
        private const int BY_ROLL = 4;
        private const int BY_PITCH = 8;
        private const float ROUND = 360;

        private readonly Carriage carriage;

        // By how many degrees it turns in a tick.
        private readonly Vector3 turn;

        public Wheel(Entity entity, Surroundings around)
            : base(entity)
        {
            carriage = around.Carriage;
            float degrees = Pace.InATick(Wording.NumberOf(entity, SPEED, Pace.USUAL_SPEED));
            Vector3 axis = Wording.HasFlag(entity, BY_ROLL) ? Vector3.UnitZ
                : Wording.HasFlag(entity, BY_PITCH) ? Vector3.UnitX : Vector3.UnitY;
            turn = axis * (Wording.HasFlag(entity, OTHER_WAY) ? -degrees : degrees);
        }

        public override void Enter()
        {
            Entity.Mover ??= new Motion { IsOn = Wording.HasFlag(Entity, IS_ON_AT_FIRST) };
            Entity.Take(Driver.Mover);
        }

        public override void Tick()
        {
            if (!Entity.Mover.IsOn)
            {
                return;
            }

            Vector3 angles = LessRounds(Entity.Angles);
            if (angles != Entity.Angles)
            {
                // Large angles are rounded so much that it would turn in jerks. It goes on from the same angle without
                // the whole rounds, so that nothing of that is drawn.
                Entity.PutAt(Entity.Place, angles);
            }

            // When the leader stops it, it tries again in the next tick.
            carriage.Move(new Step(Entity, new Pose(Entity.Place, angles + turn)));
        }

        public override void Use(Entity user) => Entity.Mover.IsOn = !Entity.Mover.IsOn;

        private static Vector3 LessRounds(Vector3 angles) =>
            new Vector3(angles.X % ROUND, angles.Y % ROUND, angles.Z % ROUND);
    }
}
