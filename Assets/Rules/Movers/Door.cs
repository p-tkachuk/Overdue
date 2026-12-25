using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>One door of a team, which may be the only one: what it does with its own words.</summary>
    internal sealed class Door : Thing
    {
        private const string SPEED = "speed";
        private const string WAIT = "wait";
        private const string TARGET = "target";
        private const double USUAL_WAIT = 3;
        private const int STAYS_UNTIL_USED = 32;

        // After so many ticks it looks again whether it can shut.
        private const long LOOKS_AGAIN = 5;

        private readonly Surroundings around;
        private readonly DoorWay way;
        private readonly Noise noise;
        private readonly string target;
        private readonly double wait;

        public Door(Entity entity, DoorWay way, Surroundings around)
            : base(entity)
        {
            this.around = around;
            this.way = way;
            noise = new Noise(entity, around.Machine);
            target = Wording.TextOf(entity, TARGET);
            wait = Wording.NumberOf(entity, WAIT, USUAL_WAIT);
            StaysUntilUsed = Wording.HasFlag(entity, STAYS_UNTIL_USED);
            Speed = Pace.InATick(Wording.NumberOf(entity, SPEED, Pace.USUAL_SPEED));
        }

        /// <summary>Set as the level is taken up.</summary>
        public Team Team { get; set; }

        public override object Together => Team;

        /// <summary>How far it would go in a tick by its own speed.</summary>
        public float Speed { get; }

        /// <summary>How long its way is.</summary>
        public float Length => way.Length;

        public bool StaysUntilUsed { get; }

        /// <summary>Whether it only tries again when it is stopped, and does not turn round.</summary>
        public bool NeverTurnsRound => wait < 0;

        public Stage Stage => Entity.Mover.Stage;

        public bool IsUnderWay => Stage is Stage.Leaving or Stage.Returning;

        /// <summary>Whether it is to shut now, or to look whether it can.</summary>
        public bool IsDue => Due != 0 && around.Now >= Due && Stage is Stage.Leaving or Stage.Away;

        /// <summary>Whether it is there to be moved by its team, and nobody else has it.</summary>
        public bool IsOurs => Entity.Driver == Driver.Mover && IsThere;

        public bool IsThere => around.IsThere(Entity);

        // For an open door, when it shuts; for one on its way out, when it looks again whether it can.
        private long Due
        {
            get => Entity.Mover.Due;
            set => Entity.Mover.Due = value;
        }

        private bool IsHeard => Team.First == this;

        public override void Enter()
        {
            if (Entity.Mover == null)
            {
                Entity.Mover = new Motion { Stage = Stage.Home };
                way.Begin();
            }

            Entity.Take(Driver.Mover);
        }

        public override void Tick() => Team.Tick(this);

        public override void Use() => Team.Use();

        /// <summary>
        /// Sets out for the other end if it is at home or on its way back. If it is there, its waiting begins anew.
        /// </summary>
        /// <returns>Whether it sets out.</returns>
        public bool Open()
        {
            if (Stage == Stage.Away)
            {
                Wait();
            }

            if (Stage is Stage.Leaving or Stage.Away)
            {
                return false;
            }

            way.SetOut();
            Entity.Mover.Stage = Stage.Leaving;
            Due = 0;
            around.Names.SetPassages(target, true);
            if (IsHeard)
            {
                noise.SetOut();
            }

            return true;
        }

        /// <summary>Uses what it names, as it does whenever it opens.</summary>
        public void UseTarget() => around.Names.UseByDoor(target, Team);

        /// <summary>
        /// Sets out for its home if nobody is in its space. If somebody is, it goes on with what it does, and looks
        /// again later.
        /// </summary>
        public void Shut()
        {
            if (Stage is Stage.Home or Stage.Returning)
            {
                return;
            }

            (Vector3 lowest, Vector3 highest) = way.FindSpace();
            if (!around.Lookout.IsFree(Entity, lowest, highest))
            {
                Due = around.Now + LOOKS_AGAIN;
                return;
            }

            Entity.Mover.Stage = Stage.Returning;
            Due = 0;
            if (IsHeard)
            {
                noise.SetOutBack();
            }
        }

        /// <summary>Its team was stopped, and so its waiting takes a tick more.</summary>
        public void LoseATick()
        {
            if (Stage == Stage.Away && Due != 0)
            {
                Due++;
            }
        }

        /// <summary>What it wants to do in this tick.</summary>
        /// <param name="share">How much of its whole way it goes in a tick.</param>
        public Step StepBy(float share)
        {
            Pose goal = Stage == Stage.Leaving ? way.Away : way.Home;
            Pose next = Pose.Of(Entity).Toward(goal, way.Length * share, out bool isThere);
            return new Step(Entity, next, isThere);
        }

        /// <summary>It has come to the end that it went to.</summary>
        public void Arrive()
        {
            if (Stage == Stage.Returning)
            {
                Entity.Mover.Stage = Stage.Home;
                around.Names.SetPassages(target, false);
                if (IsHeard)
                {
                    noise.ArriveBack();
                }

                return;
            }

            Entity.Mover.Stage = Stage.Away;
            if (Due == 0)
            {
                Wait();
            }

            if (IsHeard)
            {
                noise.Arrive();
            }
        }

        // It stands open. Some stay so until they are used.
        private void Wait() => Due = StaysUntilUsed || wait < 0 ? 0 : around.Now + Pace.Ticks(wait);
    }
}
