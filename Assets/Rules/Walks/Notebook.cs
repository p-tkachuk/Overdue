using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>The notes about everybody in a level.</summary>
    internal sealed class Notebook
    {
        private readonly Dictionary<Entity, Notes> notes = new Dictionary<Entity, Notes>();

        public Notes Of(Entity who)
        {
            if (!notes.TryGetValue(who, out Notes own))
            {
                own = new Notes();
                notes.Add(who, own);
            }

            return own;
        }
    }
}
