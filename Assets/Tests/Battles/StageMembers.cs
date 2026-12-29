using System;
using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the rules of members. The attributes are made up so that the mean of all eight is 50 for each of
    /// the three at level 0; might grows by 1 with each level, agility by 2, wisdom by 3.
    /// </summary>
    internal sealed class StageMembers : IMembers
    {
        public static readonly string[] NAMES =
            { "Boots", "Grumpos", "PAL", "Rho", "Democratus", "Stiletto", "Paco" };

        private static readonly Attributes[] AT_NOTHING =
        {
            new Attributes(60f, 40f, 20f), new Attributes(80f, 20f, 40f), new Attributes(20f, 60f, 80f),
            new Attributes(40f, 50f, 90f), new Attributes(10f, 30f, 70f), new Attributes(50f, 90f, 30f),
            new Attributes(100f, 80f, 10f), new Attributes(40f, 30f, 60f),
        };

        /// <summary>Who gained how much, such as "Rho 120".</summary>
        public List<string> Gained { get; } = new List<string>();

        public Attributes AttributesAt(string name, int level)
        {
            int row = Array.FindIndex(NAMES, one => string.Equals(one, name, StringComparison.OrdinalIgnoreCase));
            Attributes at = AT_NOTHING[row < 0 ? NAMES.Length : row];
            return new Attributes(at.Might + level, at.Agility + 2 * level, at.Wisdom + 3 * level);
        }

        public void Gain(Member member, int experience) => Gained.Add($"{member.Name} {experience}");

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int ExperienceAt(float level) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();
    }
}
