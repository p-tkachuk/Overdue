using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>The corners of the ways that trains go in a level, by their names and by their places.</summary>
    internal sealed class TrainCorners
    {
        // A train is at a corner when it is not farther from it along any axis.
        private const float NEAR = 1f;

        private readonly List<Entity> corners = new List<Entity>();
        private readonly Dictionary<string, Entity> byName =
            new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);

        /// <param name="level">All its entities are there.</param>
        public TrainCorners(Level level)
        {
            foreach (Entity entity in level.Entities)
            {
                if (Classes.Of(entity) == Classes.CORNER)
                {
                    // Of several with one name the first one counts.
                    corners.Add(entity);
                    byName.TryAdd(entity.Words.Find(WordKeys.NAME), entity);
                }
            }

            byName.Remove(string.Empty);
        }

        /// <summary>The corner with a name, in any case; null when there is none, or for no name.</summary>
        public Entity Named(string name) => byName.TryGetValue(name, out Entity corner) ? corner : null;

        /// <summary>The first corner that a train is at; null for none.</summary>
        /// <param name="lowest">Where the lowest corner of the train's box is, which is what comes to a corner.</param>
        public Entity At(Vector3 lowest) => corners.Find(corner => IsAt(corner, lowest));

        /// <summary>Whether a train is at a corner, or whatever else it may have left for.</summary>
        public static bool IsAt(Entity corner, Vector3 lowest)
        {
            Vector3 apart = Vector3.Abs(lowest - corner.Place);
            return apart.X <= NEAR && apart.Y <= NEAR && apart.Z <= NEAR;
        }
    }
}
