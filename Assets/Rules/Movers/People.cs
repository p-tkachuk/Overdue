using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Those who walk in a level: the leader of the party and others on their feet.</summary>
    internal sealed class People
    {
        private readonly Level level;

        public People(Level level) => this.level = level;

        /// <summary>Finds those whose box is touched by a box of the map.</summary>
        /// <param name="found">Is emptied and filled.</param>
        public void Find(Vector3 lowest, Vector3 highest, List<Entity> found)
        {
            level.Space.FindTouched(lowest, highest, Stops.Box, found);
            Entity leader = level.Leader;
            for (int index = found.Count - 1; index >= 0; index--)
            {
                if (found[index] != leader && !IsOnFoot(found[index]))
                {
                    found.RemoveAt(index);
                }
            }

            if (leader != null && leader.Stops != Stops.Box && IsTouched(leader, lowest, highest))
            {
                found.Add(leader);
            }
        }

        private static bool IsOnFoot(Entity entity) =>
            entity.Kind?.Nature is Nature.Character or Nature.Member or Nature.Scavenger;

        private static bool IsTouched(Entity who, Vector3 lowest, Vector3 highest)
        {
            Vector3 low = who.Place + who.Lowest;
            Vector3 high = who.Place + who.Highest;
            return low.X <= highest.X && low.Y <= highest.Y && low.Z <= highest.Z
                && high.X >= lowest.X && high.Y >= lowest.Y && high.Z >= lowest.Z;
        }
    }
}
