using System;
using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>Finds the place where the leader of the party comes into a level.</summary>
    internal static class Starts
    {
        /// <param name="entrance">
        /// The name that was asked for, in any case. Some ways ask for one that is not there. Null or empty for none.
        /// </param>
        /// <returns>Null when the map has none at all.</returns>
        public static Entity Find(Level level, string entrance)
        {
            bool isAskedFor = !string.IsNullOrEmpty(entrance);
            Entity first = null;
            foreach (Entity entity in level.Entities)
            {
                if (MapClasses.NameOf(entity.Words) != MapClasses.LEADER_START)
                {
                    continue;
                }

                bool isRight = isAskedFor
                    ? entity.Words.Has(MapKeys.NAME, entrance)
                    : !entity.Words.Has(MapKeys.NAME);
                if (isRight)
                {
                    return entity;
                }

                first ??= entity;
            }

            return first;
        }
    }
}
