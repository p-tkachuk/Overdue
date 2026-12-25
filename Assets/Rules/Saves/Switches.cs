using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>Which lamps are out in a level, and which passages the doors have opened.</summary>
    internal static class Switches
    {
        /// <param name="level">Its entities are there, and the doors stand where they stood.</param>
        public static void Read(Level level, SavedLamps lamps)
        {
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Entity door in level.Entities.Where(IsOpenDoor))
            {
                targets.Add(door.Words.Find(WordKeys.TARGET));
            }

            // One without a target opens nothing, also no passage without a name.
            targets.Remove(string.Empty);
            foreach (Entity entity in level.Entities)
            {
                string name = Classes.Of(entity);
                if (name == Classes.LAMP && NumberOf(entity) >= Lights.FIRST_SWITCHED && lamps.IsOut(NumberOf(entity)))
                {
                    level.Lights.Out.Add(NumberOf(entity));
                }
                else if (name == Classes.PASSAGE && targets.Contains(entity.Words.Find(WordKeys.NAME)))
                {
                    // One without a number is the passage 0, as when a door opens it while the level runs.
                    level.OpenPassages.Add(NumberOf(entity));
                }
            }
        }

        private static int NumberOf(Entity entity) => Words.Whole(entity.Words.Find(WordKeys.STYLE));

        private static bool IsOpenDoor(Entity entity)
        {
            string name = Classes.Of(entity);
            return (name == Classes.DOOR || name == Classes.TURNING_DOOR) && entity.Mover.Stage != Stage.Home;
        }
    }
}
