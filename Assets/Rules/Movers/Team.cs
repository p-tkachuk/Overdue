using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>
    /// Doors that move as one, such as the two halves of a gate, or a single one. All of them take as long as the
    /// shortest of their ways takes at the speed of the first, and when one is stopped all stand still.
    /// </summary>
    internal sealed class Team
    {
        private readonly List<Door> doors = new List<Door>(1);
        private readonly List<Door> moving = new List<Door>(1);
        private readonly List<Step> steps = new List<Step>(1);
        private readonly Surroundings around;

        // What its doors use can lead back to them.
        private bool isOpening;

        public Team(Surroundings around) => this.around = around;

        /// <summary>The one with the lowest number of those that are still in the level.</summary>
        public Door First
        {
            get
            {
                foreach (Door door in doors)
                {
                    if (door.IsThere)
                    {
                        return door;
                    }
                }

                return doors[0];
            }
        }

        // Most doors stand still most of the time.
        private bool HasSomethingToDo
        {
            get
            {
                foreach (Door door in doors)
                {
                    if (door.IsUnderWay || door.IsDue)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // How much of its way each door goes in a tick.
        private float Share
        {
            get
            {
                float shortest = float.PositiveInfinity;
                foreach (Door door in doors)
                {
                    shortest = Math.Min(shortest, door.Length);
                }

                float step = First.Speed;
                return step < shortest ? step / shortest : 1;
            }
        }

        /// <summary>Takes in a door. They come in the order of their numbers.</summary>
        public void Add(Door door)
        {
            doors.Add(door);
            door.Team = this;
        }

        /// <summary>
        /// Whether they are to shut goes by the first one. If not, each does what opening means where it is, as they
        /// need not be at the same place: one may have shut while somebody stood in the way of another.
        /// </summary>
        public void Use()
        {
            Door first = First;
            if (first.StaysUntilUsed && first.Stage is Stage.Leaving or Stage.Away)
            {
                Shut();
            }
            else
            {
                Open();
            }
        }

        /// <summary>A tick of one of them. They all move in that of the first.</summary>
        public void Tick(Door asked)
        {
            if (!HasSomethingToDo || asked != First)
            {
                return;
            }

            moving.Clear();
            foreach (Door door in doors)
            {
                if (door.IsOurs)
                {
                    if (door.IsDue)
                    {
                        door.Shut();
                    }

                    if (door.IsUnderWay)
                    {
                        moving.Add(door);
                    }
                }
            }

            Move();
        }

        private void Move()
        {
            if (moving.Count == 0)
            {
                return;
            }

            float share = Share;
            steps.Clear();
            foreach (Door door in moving)
            {
                steps.Add(door.StepBy(share));
            }

            int stopped = around.Carriage.Move(steps);
            if (stopped != Carriage.NOBODY)
            {
                Stop(moving[stopped]);
                return;
            }

            for (int index = 0; index < steps.Count; index++)
            {
                if (steps[index].IsLast)
                {
                    moving[index].Arrive();
                }
            }
        }

        // The leader is in the way of one of them, and none has moved.
        private void Stop(Door stopped)
        {
            foreach (Door door in doors)
            {
                door.LoseATick();
            }

            if (stopped.NeverTurnsRound)
            {
                return;
            }

            if (stopped.Stage == Stage.Returning)
            {
                Open();
                return;
            }

            Shut();
        }

        // Each as soon as nobody is in its own space.
        private void Shut()
        {
            foreach (Door door in doors)
            {
                door.Shut();
            }
        }

        private void Open()
        {
            if (isOpening || !around.Names.BeginOpening())
            {
                return;
            }

            // All of them are on their way before the first of them uses anything.
            isOpening = true;
            List<Door> opened = doors.FindAll(door => door.Open());
            foreach (Door door in opened)
            {
                door.UseTarget();
            }

            isOpening = false;
            around.Names.EndUse();
        }
    }
}
