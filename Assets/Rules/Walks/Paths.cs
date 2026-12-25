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

        // The names of all that is in the level, corners or not.
        private readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public Paths(Level level)
        {
            foreach (Entity entity in level.Entities)
            {
                string name = WalkWords.Text(entity, WalkWords.NAME);
                if (name.Length == 0)
                {
                    continue;
                }

                names.Add(name);
                if (WalkWords.IsA(entity, Corner.CLASS))
                {
                    var corner = new Corner(entity);
                    corners.Add(entity, corner);
                    if (!byName.TryGetValue(name, out List<Corner> same))
                    {
                        byName.Add(name, same = new List<Corner>());
                    }

                    same.Add(corner);
                }
            }

            foreach (Corner corner in corners.Values)
            {
                Join(corner);
            }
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

        /// <summary>What an entity asks as a corner, also when it is no more in the level.</summary>
        public Corner Of(Entity entity)
        {
            if (!corners.TryGetValue(entity, out Corner corner))
            {
                corner = new Corner(entity);
                corners.Add(entity, corner);
                Join(corner);
            }

            return corner;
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
