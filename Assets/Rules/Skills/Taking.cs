using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Skills
{
    /// <summary>
    /// Somebody on his way to a thing that he is to take, and what he does there. The party has what is in it already.
    /// </summary>
    internal sealed class Taking
    {
        // So long after the grab the thing is his, and so long after it he is let go.
        private const int TICKS_TO_THING = 7;
        private const int TICKS_TO_END = 20;

        // How he grabs goes by how high the thing lies, in heights of his box.
        private const float LOW = 0.25f;
        private const float HIGH = 0.75f;
        private const string GRAB_LOW = "grab_l";
        private const string GRAB_IN_THE_MIDDLE = "grab_m";
        private const string GRAB_HIGH = "grab_h";

        private const string CHEST_OPENS = "amb_b";
        private const double HALF_CIRCLE = 180.0;

        private readonly Level level;
        private readonly Entity taker;
        private readonly Entity thing;
        private readonly Errand errand;
        private readonly TakerHold hold;
        private readonly FoundLines screen;

        // The lines that say what was found, until they are shown.
        private IReadOnlyList<string> found;

        // The tick of the grab; null while he is on his way.
        private long? grabbed;

        /// <param name="errand">The one that brings him there. He is on it already.</param>
        /// <param name="found">The lines that say what is in the thing, from the lowest one up.</param>
        public Taking(
            Level level, Entity taker, Entity thing, Errand errand, TakerHold hold, FoundLines screen,
            IReadOnlyList<string> found)
        {
            this.level = level;
            this.taker = taker;
            this.thing = thing;
            this.errand = errand;
            this.hold = hold;
            this.screen = screen;
            this.found = found;
        }

        /// <returns>Whether it goes on. If not, he still has to be let go: <see cref="End"/>.</returns>
        public bool Tick()
        {
            if (!IsHere(taker) || (found != null && !IsHere(thing)))
            {
                return false;
            }

            if (grabbed == null)
            {
                if (taker.Walk?.Errand != errand)
                {
                    Grab();
                }

                return true;
            }

            long ticks = level.Ticks - grabbed.Value;
            if (found != null && ticks >= TICKS_TO_THING)
            {
                Take();
            }

            return ticks < TICKS_TO_END;
        }

        public void End() => hold.LetGo();

        private void Grab()
        {
            grabbed = level.Ticks;
            Vector3 way = thing.Place - taker.Place;
            // Without this a zero with a minus before it would turn him round.
            bool isAbove = way.X == 0f && way.Y == 0f;
            double yaw = isAbove ? 0.0 : Math.Atan2(way.Y, way.X) * HALF_CIRCLE / Math.PI;
            taker.MoveTo(taker.Place, new Vector3(0f, (float)yaw, 0f));

            float height = taker.Highest.Z - taker.Lowest.Z;
            string sequence = way.Z <= LOW * height ? GRAB_LOW
                : way.Z >= HIGH * height ? GRAB_HIGH : GRAB_IN_THE_MIDDLE;
            taker.Animation.Ask(new Act(sequence, ActKind.Once));
        }

        private void Take()
        {
            if (thing.Kind.Nature == Nature.Chest)
            {
                thing.Animation.Ask(new Act(CHEST_OPENS, ActKind.Hold));
                thing.IsEmpty = true;
            }
            else
            {
                level.Remove(thing);
            }

            screen.Show(found);
            found = null;
            hold.MeetOthers();
        }

        private bool IsHere(Entity entity) => level.Find(entity.Number) == entity;
    }
}
