using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>All corners of a level, and how they lead to each other.</summary>
    internal sealed class Paths
    {
        private readonly Dictionary<Entity, Corner> corners = new Dictionary<Entity, Corner>();
        private readonly Dictionary<string, List<Corner>> byName =
            new Dictionary<string, List<Corner>>(StringComparer.OrdinalIgnoreCase);

        private readonly Level level;

        // The highest number that has been looked at. What comes into the level later has a higher one.
        private int newest = -1;

        // The names of all that is in the level, corners or not.
        private readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public Paths(Level level)
        {
            this.level = level;
            TakeNew();
        }

        public int Count => corners.Count;

        /// <summary>
        /// The corner where the path of somebody begins whose target this is; null when nobody can begin there.
        /// </summary>
        public Corner FirstOf(string target)
        {
            if (!byName.TryGetValue(target, out List<Corner> same))
            {
                return null;
            }

            Corner first = same[0];
            return first.IsEnd || first.LeadsOn || first.Target.Split(Corner.BETWEEN).Any(names.Contains)
                ? first
                : null;
        }

        /// <summary>The first corner in the level with a name; null for none.</summary>
        public Entity Find(string name)
        {
            TakeNew();
            return name != null && byName.TryGetValue(name, out List<Corner> same)
                ? same.Select(corner => corner.Entity).FirstOrDefault(entity => level.Find(entity.Number) == entity)
                : null;
        }

        /// <summary>What an entity asks as a corner, also when it is no more in the level.</summary>
        public Corner Of(Entity entity)
        {
            TakeNew();
            if (!corners.TryGetValue(entity, out Corner corner))
            {
                corner = new Corner(entity);
                corners.Add(entity, corner);
                Join(corner);
            }

            return corner;
        }

        // Takes in what has come into the level since the last time. Corners may lead on to new ones.
        private void TakeNew()
        {
            int count = level.Entities.Count;
            int first = count;
            while (first > 0 && level.Entities[first - 1].Number > newest)
            {
                first--;
            }

            bool hasNewCorner = false;
            for (int index = first; index < count; index++)
            {
                Entity entity = level.Entities[index];
                newest = entity.Number;
                hasNewCorner |= TryTake(entity);
            }

            if (hasNewCorner)
            {
                foreach (Corner corner in corners.Values)
                {
                    corner.ForgetNext();
                    Join(corner);
                }
            }
        }

        // Whether it is a corner.
        private bool TryTake(Entity entity)
        {
            string name = WalkWords.Text(entity, WalkWords.NAME);
            if (name.Length == 0)
            {
                return false;
            }

            names.Add(name);
            if (!WalkWords.IsA(entity, Corner.CLASS) || corners.ContainsKey(entity))
            {
                return false;
            }

            var corner = new Corner(entity);
            corners.Add(entity, corner);
            if (!byName.TryGetValue(name, out List<Corner> same))
            {
                byName.Add(name, same = new List<Corner>());
            }

            same.Add(corner);
            return true;
        }

        // In the order of the names, and for each name in that of the numbers.
        private void Join(Corner corner)
        {
            foreach (string name in corner.Target.Split(Corner.BETWEEN))
            {
                if (byName.TryGetValue(name, out List<Corner> same))
                {
                    foreach (Corner other in same.Where(one => one != corner))
                    {
                        corner.Add(other);
                    }
                }
            }
        }
    }
}
