using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// A lift, which goes up with the leader and comes down after him. It sets out and arrives softly: from one tick to
    /// the next its step grows or shrinks by no more than a fixed length.
    /// </summary>
    internal sealed class Lift : Thing
    {
        private const string ORIGIN = "origin";
        private const string HEIGHT = "height";
        private const double USUAL_LIP = 8;
        private const double STAYS_UP = 3;
        private const double STAYS_AFTER_HIM = 1;

        // In units, for a tick.
        private const float CHANGE = 5;
        private const float LONGEST = 20;

        private readonly Surroundings around;
        private readonly Vector3 up;
        private readonly Vector3 down;

        public Lift(Entity entity, Surroundings around)
            : base(entity)
        {
            this.around = around;
            up = Wording.PlaceOf(entity, ORIGIN);

            // Without a height it gives way by its own, of which its lip is left.
            double height = Wording.NumberOf(entity, HEIGHT);
            down = up - Vector3.UnitZ
                * (height == 0 ? Straight.LengthOf(entity, Vector3.UnitZ, USUAL_LIP) : (float)height);
        }

        private Motion Motion => Entity.Mover;

        public override void Enter()
        {
            Entity.Mover ??= new Motion { Stage = Stage.Home };
            Entity.Take(Driver.Mover);
        }

        /// <summary>The leader is in its zone.</summary>
        public void Heed()
        {
            if (Motion.Stage == Stage.Home)
            {
                SetOut(Stage.Leaving);
            }
            else if (Motion.Stage == Stage.Away)
            {
                Motion.Due = around.Now + Pace.Ticks(STAYS_AFTER_HIM);
            }
        }

        public override void Tick()
        {
            if (Motion.Stage == Stage.Away && around.Now >= Motion.Due)
            {
                SetOut(Stage.Returning);
            }

            if (Motion.Stage is Stage.Leaving or Stage.Returning)
            {
                Move();
            }
        }

        private void SetOut(Stage stage)
        {
            Motion.Stage = stage;
            Motion.Step = 0;
            Motion.Due = 0;
        }

        private void Move()
        {
            bool isLeaving = Motion.Stage == Stage.Leaving;
            var goal = new Pose(isLeaving ? up : down, Entity.Angles);
            float left = Vector3.Distance(Entity.Place, goal.Place);
            float step = Math.Min(Math.Min(Motion.Step + CHANGE, LONGEST), LongestThatStillEndsSoftly(left));
            Pose next = Pose.Of(Entity).Toward(goal, step, out bool isThere);
            if (!around.Carriage.Move(new Step(Entity, next)))
            {
                SetOut(isLeaving ? Stage.Returning : Stage.Leaving);
                return;
            }

            Motion.Step = step;
            if (isThere)
            {
                Motion.Stage = isLeaving ? Stage.Away : Stage.Home;
                Motion.Step = 0;
                Motion.Due = isLeaving ? around.Now + Pace.Ticks(STAYS_UP) : 0;
            }
        }

        // The rest of the way is gone in steps of which each is shorter than the one before by the same length, and the
        // last no longer than that. This is the first of them.
        private static float LongestThatStillEndsSoftly(float left)
        {
            // So many steps of one, two, three and more changes hold the rest.
            float steps = MathF.Max(1, MathF.Ceiling((MathF.Sqrt(1 + 4 * 2 * left / CHANGE) - 1) / 2));
            return left / steps + CHANGE * (steps - 1) / 2;
        }
    }
}
