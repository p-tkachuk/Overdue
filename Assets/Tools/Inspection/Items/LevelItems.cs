using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// The items of a level: one for each entity, one for each thing of the map that is not there, and one for each wall
    /// that is not seen. Left out are the world itself, what only had a use in the editor of the maps, and the leader, who
    /// is not of the map: he is only there for the player to walk. Who comes in or leaves while the level runs is told by
    /// <see cref="Refresh"/>.
    /// </summary>
    internal sealed class LevelItems
    {
        private readonly Level level;
        private readonly ItemWriter writer;
        private readonly IReadOnlyList<SceneItem> walls;
        private readonly Dictionary<Entity, SceneItem> ofEntities = new Dictionary<Entity, SceneItem>();
        private readonly Dictionary<object, SceneItem> ofAbsent = new Dictionary<object, SceneItem>();

        private (int Count, int Last) seen = (-1, 0);

        /// <param name="levels">Makes the models that are not there, beside the level.</param>
        /// <param name="isInvisible">Whether nothing is seen of a picture, by its name.</param>
        public LevelItems(Level level, ILevels levels, IKinds kinds, Func<string, bool> isInvisible)
        {
            this.level = level;
            writer = new ItemWriter(level, levels, kinds);
            walls = UnseenWalls.Of(level.Map, isInvisible).ToArray();
            Refresh();
        }

        public IReadOnlyList<SceneItem> All { get; private set; } = Array.Empty<SceneItem>();

        /// <summary>Looks whether somebody has come or gone.</summary>
        /// <returns>Whether <see cref="All"/> is another list now. Items that stay are the same ones.</returns>
        public bool Refresh()
        {
            IReadOnlyList<Entity> entities = level.Entities;
            (int, int) now = (entities.Count, entities.Count == 0 ? 0 : entities[entities.Count - 1].Number);
            if (now == seen)
            {
                return false;
            }

            seen = now;
            var items = new List<SceneItem>();
            foreach (Entity entity in entities.Where(entity => entity != level.Leader))
            {
                Take(ofEntities, entity, () => writer.Of(entity), items);
            }

            foreach (IReadOnlyDictionary<string, string> thing in AbsentThings.Of(level))
            {
                Take(ofAbsent, thing, () => writer.OfAbsent(thing), items);
            }

            items.AddRange(walls);
            All = items;
            return true;
        }

        // Null is kept as well, for one that is not listed.
        private static void Take<T>(
            Dictionary<T, SceneItem> made, T key, Func<SceneItem> make, ICollection<SceneItem> into)
        {
            if (!made.TryGetValue(key, out SceneItem item))
            {
                item = make();
                made.Add(key, item);
            }

            if (item != null)
            {
                into.Add(item);
            }
        }
    }
}
