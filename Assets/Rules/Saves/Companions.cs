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
            string name = records.Find(member.Name)?.Text(WordKeys.CLASS);
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            Entity first = level.Entities.FirstOrDefault(
                one => string.Equals(one.Words.Find(WordKeys.CLASS), name, StringComparison.OrdinalIgnoreCase));
            return first != null && first != level.Leader && first.Place == member.Place ? first : null;
        }
    }
}
