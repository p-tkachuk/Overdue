using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>
    /// The leader's walk in one level: who it is that is walked, whether the keys count for him, and whom he touches.
    /// </summary>
    internal sealed class LeaderWalkRun : ILeaderWalkRun
    {
        // How much larger than he is the box is that touches zones, to every side.
        private const float REACH = 2f;

        private const float HALF_CIRCLE = 180f;

        private readonly Level level;
        private readonly IMoversRun movers;
        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Buttons buttons;

        private readonly Facing facing = new Facing();
        private readonly List<Entity> met = new List<Entity>();
        private readonly List<Entity> zones = new List<Entity>();
        private readonly Walker walker;

        // Whom this part has taken; null for nobody.
        private Entity taken;

        // Whether somebody else has driven him since he was last walked.
        private bool wasDriven;

        public LeaderWalkRun(Level level, IMoversRun movers, Clock clock, Holds holds, Buttons buttons)
        {
            this.level = level;
            this.movers = movers;
            this.clock = clock;
            this.holds = holds;
            this.buttons = buttons;
            walker = new Walker(met);
            taken = level.Leader;
            if (taken != null)
            {
                // Whom nobody else has goes on with the speed of the record, as a save may have caught him falling.
                wasDriven = taken.Driver != Driver.Nobody && taken.Driver != Driver.Keys;
                taken.Take(Driver.Keys);
            }
        }

        public bool IsLed { get; private set; }

        public IReadOnlyList<Entity> Met => met;

        public void Frame(float yaw)
        {
            IsLed = false;
            met.Clear();
            if (clock.Seconds <= 0f)
            {
                return;
            }

            TakeLeader();
            Entity him = taken;
            if (him == null)
            {
                return;
            }

            if (IsDriven(him))
            {
                wasDriven = true;
                TouchZones(him);
                return;
            }

            BeginAgain(him);
            Walk(him, yaw);
            TouchZones(him);
            for (int index = 0; index < met.Count; index++)
            {
                movers.Touch(met[index], him);
            }
        }

        public void Throw(Vector3 speed)
        {
            TakeLeader();
            if (taken != null && !IsDriven(taken))
            {
                // Otherwise the next frame would do that, and the throw would be lost.
                BeginAgain(taken);
                taken.Velocity = speed;
            }
        }

        // Somebody who has him stands above the keys.
        private static bool IsDriven(Entity him) => him.Driver > Driver.Keys;

        private void TakeLeader()
        {
            Entity leader = level.Leader;
            if (leader != taken)
            {
                if (taken != null)
                {
                    // Nobody moves him from here on, unless somebody has him who writes his speed.
                    taken.Velocity = IsDriven(taken) ? taken.Velocity : Vector3.Zero;
                    taken.LetGo(Driver.Keys);
                }

                taken = leader;
                wasDriven = true;
            }

            taken?.Take(Driver.Keys);
        }

        // Who was driven by somebody else begins at rest, facing as he was put.
        private void BeginAgain(Entity him)
        {
            if (wasDriven)
            {
                wasDriven = false;
                him.Velocity = Vector3.Zero;
                facing.Reset();
            }
        }

        private void Walk(Entity him, float yaw)
        {
            bool isFree = holds.Of(Things.Leader) == Holder.Walking && holds.Of(Things.Keys) == Holder.Walking;
            Wish wish = isFree ? buttons.Read() : default;
            IsLed = wish.IsHeld;
            Push push = default;
            Vector3 angles = him.Angles;
            if (wish.HasWay)
            {
                float way = (yaw + wish.Turn) * MathF.PI / HALF_CIRCLE;
                push = new Push(new Vector3(MathF.Cos(way), MathF.Sin(way), 0f), wish.Speed);
                angles = new Vector3(0f, yaw + facing.TurnTo(wish.Turn, clock.Seconds), 0f);
                if (him.Animation.IsAsked)
                {
                    // A dialog that had him play something may let go of him without ending that, and he would slide.
                    him.Animation.Clear();
                }
            }

            walker.Move(him, level.Space, push, angles, clock.Seconds);
        }

        private void TouchZones(Entity him)
        {
            var reach = new Vector3(REACH);
            level.Space.FindTouched(
                him.Place + him.Lowest - reach, him.Place + him.Highest + reach, Stops.Zone, zones);
            for (int index = 0; index < zones.Count; index++)
            {
                if (zones[index] != him)
                {
                    movers.Touch(zones[index], him);
                }
            }
        }
    }
}
