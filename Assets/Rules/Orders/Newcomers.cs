using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>Who was made since the last tick, and was not seen anywhere yet.</summary>
    internal sealed class Newcomers
    {
        private readonly Level level;
        private readonly HashSet<Entity> made = new HashSet<Entity>();
        private long madeAt;

        public Newcomers(Level level) => this.level = level;

        public void Add(Entity who)
        {
            if (madeAt != level.Ticks)
            {
                made.Clear();
                madeAt = level.Ticks;
            }

            made.Add(who);
        }

        public bool Has(Entity who) => madeAt == level.Ticks && made.Contains(who);
    }
}
