using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// What the part needs of the rules of characters and things. Whatever it has no need of throws.
    /// </summary>
    internal sealed class MadeUpRules : IMembers, IThings
    {
        private readonly IGameRecords records;

        public MadeUpRules(IGameRecords records) => this.records = records;

        /// <summary>Who has gained experience, and how much, in order.</summary>
        public List<(string, int)> Gained { get; } = new List<(string, int)>();

        public void Gain(Member member, int experience)
        {
            if (experience != 0)
            {
                Gained.Add((member.Name, experience));
                member.Experience += experience;
            }
        }

        /// <summary>Level 2 takes 1,000, level 3 another 2,000, level 4 another 3,000 and so on.</summary>
        public int ExperienceAt(float level)
        {
            double whole = Math.Floor(level);
            return (int)(500.0 * whole * (whole - 1.0) + 1000.0 * whole * (level - whole));
        }

        public bool Give(Party party, string name, int count = 1)
        {
            GameRecord record = records.Find(name);
            if (record == null)
            {
                return false;
            }

            if (record.Is("type", "mystech"))
            {
                for (; count > 0; count--)
                {
                    party.Things.Add(new Thing(record.Name));
                }
            }
            else if (party.Things.FirstOrDefault(one => one.Name == record.Name && one.Own.Count == 0) is Thing held)
            {
                held.Count += count;
            }
            else
            {
                party.Things.Add(new Thing(record.Name, count));
            }

            return true;
        }

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public int LevelAt(int experience) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public Slot? SlotOf(GameRecord thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) => throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();
    }
}
