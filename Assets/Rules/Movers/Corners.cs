using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>The corners of the ways of trains, by their names.</summary>
    internal sealed class Corners
    {
        /// <summary>The class of a corner.</summary>
        public const string CLASS = "path_corner";

        private const string NEXT = "target";

        private readonly Level level;
        private readonly Dictionary<string, Entity> corners =
            new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);

        public Corners(Level level) => this.level = level;

        public void Add(Entity corner) => corners.TryAdd(Wording.TextOf(corner, Names.NAME), corner);

        /// <summary>The corner that a train or another corner names; null when there is none.</summary>
        public Entity After(Entity entity) => entity == null ? null : Find(Wording.TextOf(entity, NEXT));

        /// <summary>The corner of a name; null when the level has none.</summary>
        public Entity Find(string name) =>
            !string.IsNullOrEmpty(name) && corners.TryGetValue(name, out Entity corner)
                && level.Find(corner.Number) == corner
                ? corner
                : null;
    }
}
