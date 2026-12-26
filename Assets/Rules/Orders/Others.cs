using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// All in a level but the world, for a "foreach" that is quick and makes no garbage: a dialog can look for a
    /// hundred names in a frame. Nothing may come or go meanwhile.
    /// </summary>
    internal struct Others
    {
        public const int WORLD = 0;

        private readonly IReadOnlyList<Entity> entities;
        private int next;

        public Others(Level level)
        {
            entities = level.Entities;
            next = 0;
            Current = null;
        }

        public Entity Current { get; private set; }

        public Others GetEnumerator() => this;

        public bool MoveNext()
        {
            while (next < entities.Count)
            {
                Current = entities[next];
                next++;
                if (Current.Number != WORLD)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
