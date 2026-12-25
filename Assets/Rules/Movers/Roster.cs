using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>The things of this part that are in a level, by the numbers of their entities.</summary>
    internal sealed class Roster
    {
        private readonly Dictionary<int, Thing> things = new Dictionary<int, Thing>();

        public void Add(Thing thing) => things.Add(thing.Entity.Number, thing);

        public void Remove(Thing thing) => things.Remove(thing.Entity.Number);

        /// <summary>Null for an entity that is for others.</summary>
        public Thing Find(Entity entity) =>
            entity != null && things.TryGetValue(entity.Number, out Thing thing) && thing.Entity == entity
                ? thing
                : null;
    }
}
