using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>
    /// Those whom scripts have made for this battle, and who wait until somebody comes into it who needs a body.
    /// </summary>
    internal sealed class WaitingBodies
    {
        private readonly Level level;
        private readonly HashSet<Entity> all = new HashSet<Entity>();

        public WaitingBodies(Level level) => this.level = level;

        /// <summary>From now on he waits, if he does not already.</summary>
        public void Add(Entity made) => all.Add(made);

        /// <summary>
        /// The one who comes first in the level, however long the others have waited. He waits no more. Null when
        /// nobody waits who is still in the level.
        /// </summary>
        public Entity Take()
        {
            Entity first = level.Entities.FirstOrDefault(all.Contains);
            all.Remove(first);
            return first;
        }
    }
}
