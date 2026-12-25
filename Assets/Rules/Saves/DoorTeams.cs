using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>The teams of all doors of a level, by the word that those of a team have in common.</summary>
    internal sealed class DoorTeams
    {
        private readonly Dictionary<string, DoorTeam> teams = new Dictionary<string, DoorTeam>(StringComparer.Ordinal);

        public DoorTeams(Level level)
        {
            foreach (Entity entity in level.Entities)
            {
                string word = entity.Words.Find(WordKeys.TEAM);
                if (word.Length > 0 && IsDoor(Classes.Of(entity)))
                {
                    if (!teams.TryGetValue(word, out DoorTeam team))
                    {
                        team = new DoorTeam();
                        teams.Add(word, team);
                    }

                    team.Add(entity);
                }
            }
        }

        /// <summary>The team of a door of the level; null for one that goes alone.</summary>
        public DoorTeam Of(Entity door) =>
            teams.TryGetValue(door.Words.Find(WordKeys.TEAM), out DoorTeam team) ? team : null;

        private static bool IsDoor(string name) => name == Classes.DOOR || name == Classes.TURNING_DOOR;
    }
}
