using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Sounds
{
    /// <summary>
    /// Who in the level is shut off from the ear: in an area of the map to which no open passage leads from there, or,
    /// for those that are heard only in sight, out of sight of it. The leader never is.
    /// </summary>
    internal sealed class ShutOff
    {
        // Who touches an area with so much more on each side of his box is in it.
        private static readonly Vector3 AROUND = Vector3.One;

        // Null while there is no level, and in one that is not divided.
        private IAreas areas;
        private Entity leader;

        // How often the answers have changed; from the first level on it is above 0.
        private int turn;
        private bool hasListened;

        public void Enter(Level level)
        {
            areas = level.Map?.Areas();
            hasListened = false;
            turn++;
        }

        public void Leave()
        {
            areas = null;
            leader = null;
        }

        /// <param name="isTick">
        /// Whether the level has gone on by a tick. Only then, and at first, it is looked from where the ear is now: the
        /// game finds out once a tick who is heard.
        /// </param>
        public void Frame(Vector3 ear, Level level, bool isTick)
        {
            leader = level.Leader;
            if (areas != null && (isTick || !hasListened) && areas.GoTo(ear, level.OpenPassages))
            {
                turn++;
            }

            hasListened = true;
        }

        /// <param name="mustBeSeen">Whether he is heard only while he is in sight of the ear.</param>
        /// <param name="last">
        /// The last answer about the same one. The map is only asked again when he has moved, a passage was opened or
        /// shut, or the ear sees something else.
        /// </param>
        public bool Has(Entity entity, bool mustBeSeen, ref Answer last)
        {
            if (areas == null || entity == leader)
            {
                return false;
            }

            Vector3 lowest = entity.Lowest;
            Vector3 highest = entity.Highest;
            if (entity.Look.Body > 0 && entity.Angles != Vector3.Zero)
            {
                // However a body of the map is turned, it does not reach out of this.
                Vector3 farthest = Vector3.Max(Vector3.Abs(lowest), Vector3.Abs(highest));
                highest = new Vector3(Math.Max(farthest.X, Math.Max(farthest.Y, farthest.Z)));
                lowest = -highest;
            }

            lowest += entity.Place - AROUND;
            highest += entity.Place + AROUND;
            if (last.Turn != turn || last.Lowest != lowest || last.Highest != highest || last.MustBeSeen != mustBeSeen)
            {
                bool isShutOff = !areas.AreJoinedTo(lowest, highest)
                    || (mustBeSeen && !areas.IsInSight(lowest, highest));
                last = new Answer(turn, lowest, highest, mustBeSeen, isShutOff);
            }

            return last.IsShutOff;
        }

        /// <summary>What was found out about one box, and when.</summary>
        public readonly struct Answer
        {
            public Answer(int turn, Vector3 lowest, Vector3 highest, bool mustBeSeen, bool isShutOff)
            {
                Turn = turn;
                Lowest = lowest;
                Highest = highest;
                MustBeSeen = mustBeSeen;
                IsShutOff = isShutOff;
            }

            /// <summary>0 for none yet.</summary>
            public int Turn { get; }

            public Vector3 Lowest { get; }

            public Vector3 Highest { get; }

            public bool MustBeSeen { get; }

            public bool IsShutOff { get; }
        }
    }
}
