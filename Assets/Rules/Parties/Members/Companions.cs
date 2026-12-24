using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>Who is in the party, and who leads it.</summary>
    internal sealed class Companions
    {
        // For the first one of all.
        private const int NO_EXPERIENCE = 1;

        private static readonly IReadOnlyList<string> WORLD_SKILLS = new[]
        {
            "picklock", "tractor", "yammer", "comptalk", "throwloonie", "analyze", "ragemight",
        };

        private readonly IGameRecords records;
        private readonly MemberFigures figures;

        public Companions(IGameRecords records, MemberFigures figures)
        {
            this.records = records;
            this.figures = figures;
        }

        /// <summary>
        /// The member of a name, a new one among the others if need be; null when no character has it.
        /// </summary>
        public Member Meet(Party party, string name)
        {
            Member known = party.Find(name);
            GameRecord record = records.Find(name);
            if (known != null || record == null || !record.Has(RecordWords.CLASS))
            {
                return known;
            }

            var member = new Member(record.Name) { Experience = ExperienceFor(party) };
            foreach (string skill in WORLD_SKILLS.Where(record.Has))
            {
                member.WorldSkills.Add(new WorldSkill(skill, record.Number(skill)));
            }

            figures.WorkOut(member);
            member.ToldLevel = member.Level;
            party.Others.Add(member);
            return member;
        }

        /// <returns>The member of a name who is in the party now; null when nobody of that name is.</returns>
        public Member Join(Party party, string name)
        {
            Member member = InParty(party, name);
            if (member != null || party.Members.Count >= Party.MOST)
            {
                return member;
            }

            member = Meet(party, name);
            if (member == null)
            {
                return null;
            }

            party.Others.Remove(member);
            party.Members.Add(member);
            member.ToldLevel = member.Level;
            if (party.Members.Count == 1)
            {
                party.Leader = member;
            }

            return member;
        }

        public void Leave(Party party, string name)
        {
            Member member = InParty(party, name);
            if (member == null)
            {
                return;
            }

            party.Members.Remove(member);
            party.Others.Add(member);
            if (party.Leader == member)
            {
                party.Leader = party.Members.FirstOrDefault();
            }
        }

        /// <returns>Whether the character leads now.</returns>
        public bool Lead(Party party, string name)
        {
            Member member = Join(party, name);
            if (member == null)
            {
                return false;
            }

            party.Leader = member;
            return true;
        }

        public void LeadNext(Party party)
        {
            if (party.Members.Count > 0)
            {
                party.Leader = party.Members[(party.Members.IndexOf(party.Leader) + 1) % party.Members.Count];
            }
        }

        private static Member InParty(Party party, string name) => party.Members.FirstOrDefault(
            one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));

        // Half way from the least in the party to the average, so that nobody has to wait for the new one.
        private static int ExperienceFor(Party party)
        {
            if (party.Members.Count == 0)
            {
                return NO_EXPERIENCE;
            }

            long average = party.Members.Sum(one => (long)one.Experience) / party.Members.Count;
            return (int)((average + party.Members.Min(one => one.Experience)) / 2);
        }
    }
}
