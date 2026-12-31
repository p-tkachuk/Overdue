using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>A body that goes from corner to corner.</summary>
    internal sealed class Train : Thing
    {
        private const string SPEED = "speed";
        private const string WAIT = "wait";
        private const string ENTRY = "sequence";
        private const int IS_ON_AT_FIRST = 1;
        private const int HALTS_WITH_A_USE = 2;

        private readonly Surroundings around;
        private readonly Corners corners;
        private readonly Noise noise;
        private readonly float speed;

        public Train(Entity entity, Surroundings around)
            : base(entity)
        {
            this.around = around;
            corners = around.Corners;
            noise = new Noise(entity, around.Machine);
            speed = Pace.InATick(Wording.NumberOf(entity, SPEED, Pace.USUAL_SPEED));
        }

        private Motion Motion => Entity.Mover;

        public override void Enter()
        {
            Entity.Mover ??= Begin();
            Entity.Take(Driver.Mover);
        }

        public override void Tick()
        {
            if (!Motion.IsOn || around.Now < Motion.Due)
            {
                return;
            }

            if (Motion.Corner == null)
            {
                Motion.IsOn = false;
                return;
            }

            if (Motion.Due != 0)
            {
                // In the tick in which it is due it only takes up its speed, and it goes from the next one on.
                bool takesUpSpeed = Motion.Due == around.Now;
                Motion.Due = 0;
                noise.SetOut();
                if (takesUpSpeed)
                {
                    return;
                }
            }

            Pose next = Pose.Of(Entity).Toward(PoseAt(Motion.Corner), speed, out bool isThere);
            if (!around.Carriage.Move(new Step(Entity, next)))
            {
                return;
            }

            string entry = FindEntry(isThere);
            if (isThere)
            {
                Arrive();
            }

            // Last, as anything can come of it, even a use of this train.
            if (entry.Length > 0)
            {
                around.Requests.RunEntry(entry);
            }
        }

        public override void Use(Entity user)
        {
            if (!Motion.IsOn)
            {
                Motion.IsOn = Motion.Corner != null;
                Motion.Due = Motion.IsOn ? around.Now + 1 : 0;
            }
            else if (Wording.HasFlag(Entity, HALTS_WITH_A_USE))
            {
                // It hums on while it stands, as in the game, where only arriving ends that.
                Motion.IsOn = false;
                Motion.StaysOn = false;
                Motion.Due = 0;
            }
        }

        /// <summary>
        /// It is called to a corner, and goes on from there. One that is on its way or waits to go on does not mind.
        /// </summary>
        public void ComeTo(Entity corner)
        {
            if (Motion.IsOn)
            {
                return;
            }

            Motion.Corner = corner;
            Motion.IsOn = true;
            Motion.Due = around.Now + 1;
            Motion.StaysOn = true;

            // What the corner has for trains is not for one that was called.
            Motion.HasFired = true;
        }

        // It stands at its first corner.
        private Motion Begin()
        {
            Entity next = corners.After(corners.After(Entity));
            bool isOn = next != null
                && (Wording.HasFlag(Entity, IS_ON_AT_FIRST) || Wording.TextOf(Entity, Names.NAME).Length == 0);
            return new Motion { Corner = next, IsOn = isOn, Due = isOn ? around.Now + 1 : 0 };
        }

        // Its lowest corner goes to the corner of the way.
        private Pose PoseAt(Entity corner) => new Pose(corner.Place - Entity.Lowest, Entity.Angles);

        // What the corner that it goes to has for it, once, as soon as it touches that; empty for nothing.
        private string FindEntry(bool isThere)
        {
            if (Motion.HasFired || !(isThere || IsTouched(Motion.Corner)))
            {
                return string.Empty;
            }

            Motion.HasFired = true;
            return Wording.TextOf(Motion.Corner, ENTRY);
        }

        private void Arrive()
        {
            Entity corner = Motion.Corner;
            double wait = Wording.NumberOf(corner, WAIT);
            Motion.Corner = corners.After(corner);
            Motion.HasFired = false;
            Motion.IsOn = wait >= 0 && Motion.Corner != null;
            Motion.StaysOn &= Motion.Corner == null;

            // Without a wait it takes up its speed for the next corner at once.
            Motion.Due = Motion.IsOn ? around.Now + (wait > 0 ? Pace.Ticks(wait) : 0) : 0;
            if (wait < 0 && Motion.Corner != null)
            {
                noise.ArriveAndHum();
            }
            else
            {
                noise.Arrive();
            }
        }

        private bool IsTouched(Entity corner)
        {
            Vector3 low = Entity.Place + Entity.Lowest - corner.Place - corner.Highest;
            Vector3 high = Entity.Place + Entity.Highest - corner.Place - corner.Lowest;
            return low.X <= 0 && low.Y <= 0 && low.Z <= 0 && high.X >= 0 && high.Y >= 0 && high.Z >= 0;
        }
    }
}
