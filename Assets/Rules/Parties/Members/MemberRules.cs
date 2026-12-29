using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The rules of members, as the rest of the program calls them. What is missing does nothing here, so that the
    /// classes behind need not ask.
    /// </summary>
    internal sealed class MemberRules : IMembers
    {
        private readonly IGameRecords records;
        private readonly AttributeTable attributes;
        private readonly MemberFigures figures;
        private readonly Companions companions;

        public MemberRules(IGameRecords records, AttributeTable attributes, MemberFigures figures)
        {
            this.records = records;
            this.attributes = attributes;
            this.figures = figures;
            companions = new Companions(records, figures);
        }

        public Member Meet(Party party, string name) =>
            party == null || name == null ? null : companions.Meet(party, name);

        public bool Join(Party party, string name) =>
            party != null && name != null && companions.Join(party, name) != null;

        public void Leave(Party party, string name)
        {
            if (party != null && name != null)
            {
                companions.Leave(party, name);
            }
        }

        public bool Lead(Party party, string name) => party != null && name != null && companions.Lead(party, name);

        public void LeadNext(Party party)
        {
            if (party != null)
            {
                companions.LeadNext(party);
            }
        }

        public int ExperienceAt(float level) => Levels.ExperienceAt(level);

        public int LevelAt(int experience) => Levels.At(experience);

        public Attributes AttributesAt(string name, int level) => attributes.At(name, level);

        public void SetLevel(Member member, int level)
        {
            if (member != null && member.Level != level)
            {
                member.Experience = Levels.ExperienceAt(level);
                figures.WorkOut(member);
            }
        }

        public void RaiseAll(Party party, float level)
        {
            int least = Levels.ExperienceAt(level);
            foreach (Member member in party?.Everybody.Where(one => one.Experience < least) ?? Array.Empty<Member>())
            {
                member.Experience = least;
                figures.WorkOut(member);
            }
        }

        public void Gain(Member member, int experience)
        {
            if (member != null && experience != 0)
            {
                member.Experience = Limits.Sum(member.Experience, experience);
                figures.WorkOut(member);
            }
        }

        public void WorkOut(Member member)
        {
            if (member != null)
            {
                figures.WorkOut(member);
            }
        }

        public void Limit(Party party)
        {
            if (party != null)
            {
                Limit(party.Members);
                Limit(party.Others);
            }
        }

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            FigureRules.WorkOut(attributes, bodyBonus, mindBonus, effects);

        public bool Learn(Party party, string skill)
        {
            GameRecord record = records.Find(skill);
            Member owner = record == null ? null : party?.Find(record.Text(RecordWords.OWNER));
            if (owner == null)
            {
                return false;
            }

            owner.Skills.Add(record.Name);
            figures.WorkOut(owner);
            return true;
        }

        public void Forget(Party party, string skill)
        {
            foreach (Member member in party?.Members ?? Array.Empty<Member>())
            {
                string known = member.Skills.FirstOrDefault(
                    one => string.Equals(one, skill, StringComparison.OrdinalIgnoreCase));
                if (known != null)
                {
                    member.Skills.Remove(known);
                    figures.WorkOut(member);
                    return;
                }
            }
        }

        private static void Limit(IList<Member> members)
        {
            for (int index = 0; index < members.Count; index++)
            {
                MemberFigures.Limit(members[index]);
            }
        }
    }
}
