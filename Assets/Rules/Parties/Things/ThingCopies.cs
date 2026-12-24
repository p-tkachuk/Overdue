using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// Copies of the records of a story, which share nothing that can change with what they were made of.
    /// </summary>
    internal static class ThingCopies
    {
        /// <summary>So many things that are like another one, with the same values of their own.</summary>
        public static Thing Copy(this Thing thing, int count)
        {
            var copy = new Thing(thing.Name, count);
            foreach (OwnValue value in thing.Own)
            {
                copy.Own.Add(value.Kind == OwnKind.Bytes
                    ? new OwnValue(value.Key, value.Whole, (byte[])value.Bytes?.Clone())
                    : value);
            }

            return copy;
        }

        public static Member Copy(this Member member)
        {
            var copy = new Member(member.Name)
            {
                Experience = member.Experience,
                Level = member.Level,
                ToldLevel = member.ToldLevel,
                Attributes = member.Attributes,
                Health = member.Health,
                MostHealth = member.MostHealth,
                Nrg = member.Nrg,
                MostNrg = member.MostNrg,
                NrgAtOnce = member.NrgAtOnce,
                Bouge = member.Bouge,
                MostBouge = member.MostBouge,
                Shields = member.Shields,
                MostShields = member.MostShields,
                BodyBonus = member.BodyBonus,
                MindBonus = member.MindBonus,
                Place = member.Place,
                Unread = (byte[])member.Unread?.Clone(),
            };
            foreach (Thing worn in member.Worn)
            {
                copy.Worn.Add(worn.Copy(worn.Count));
            }

            foreach (string skill in member.Skills)
            {
                copy.Skills.Add(skill);
            }

            foreach (WorldSkill skill in member.WorldSkills)
            {
                copy.WorldSkills.Add(new WorldSkill(skill.Name, skill.Level));
            }

            return copy;
        }
    }
}
