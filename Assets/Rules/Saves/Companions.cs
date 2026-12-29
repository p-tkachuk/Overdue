using System;
using System.Linq;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>Who of a level's entities is who of the party.</summary>
    internal sealed class Companions
    {
        private readonly IGameRecords records;

        /// <param name="records">Asked for the classes of the members.</param>
        public Companions(IGameRecords records)
        {
            this.records = records;
        }

        /// <summary>The entity of a member; null for one who is not in the level.</summary>
        public static Entity Find(Member member, Party party, Level level)
        {
            if (member == party.Leader)
            {
                return level.Leader;
            }

            for (int index = 0; index < level.Companions.Count; index++)
            {
                if (member == party.At(index + 1))
                {
                    return level.Companions[index];
                }
            }

            return null;
        }

        /// <summary>Whether an entity is of the class of somebody in the party, or in one that waits.</summary>
        public bool AreIn(Party party, Entity entity) =>
            party.Members.Select(one => one.Name).Concat(party.Waiting.SelectMany(one => one.Members))
                .Any(name => IsOf(entity, ClassOf(name)));

        /// <summary>Finds those who follow the leader among the entities of a new level.</summary>
        /// <param name="level">Has all its entities and its leader.</param>
        /// <param name="party">That of the same save.</param>
        public void Put(Level level, Party party)
        {
            for (int index = 0; index < level.Companions.Count; index++)
            {
                if (party.At(index + 1) is Member member)
                {
                    level.Companions[index] = FindByClass(member, level);
                }
            }
        }

        // The first of the class is it or nobody.
        private Entity FindByClass(Member member, Level level)
        {
            string name = ClassOf(member.Name);
            Entity first = level.Entities.FirstOrDefault(one => IsOf(one, name));
            return first != null && first != level.Leader && first.Place == member.Place ? first : null;
        }

        // Null or empty for one of whom the game has no record.
        private string ClassOf(string member) => records.Find(member)?.Text(WordKeys.CLASS);

        private static bool IsOf(Entity entity, string name) => !string.IsNullOrEmpty(name)
            && string.Equals(entity.Words.Find(WordKeys.CLASS), name, StringComparison.OrdinalIgnoreCase);
    }
}
