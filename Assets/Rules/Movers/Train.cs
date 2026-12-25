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

        public Train(Entity entity, Surroundings around, Corners corners)
            : base(entity)
        {
            this.around = around;
            this.corners = corners;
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
                Motion.Due = 0;
                noise.SetOut();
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

        public override void Use()
        {
            if (!Motion.IsOn)
            {
                Motion.IsOn = Motion.Corner != null;
                Motion.Due = Motion.IsOn ? around.Now + 1 : 0;
            }
            else if (Wording.HasFlag(Entity, HALTS_WITH_A_USE))
            {
                Motion.IsOn = false;
                Motion.Due = 0;
                noise.Halt();
            }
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
            Motion.Due = Motion.IsOn ? around.Now + Pace.Ticks(wait) : 0;
            noise.Arrive();
        }

        private bool IsTouched(Entity corner)
        {
            Vector3 low = Entity.Place + Entity.Lowest - corner.Place - corner.Highest;
            Vector3 high = Entity.Place + Entity.Highest - corner.Place - corner.Lowest;
            return low.X <= 0 && low.Y <= 0 && low.Z <= 0 && high.X >= 0 && high.Y >= 0 && high.Z >= 0;
        }
    }
}
