using System;
using System.Collections.Generic;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Gives things to a party and takes them. What this part has no use for is not there.</summary>
    internal sealed class MadeUpThings : IThings
    {
        private readonly IGameRecords records;

        public MadeUpThings(IGameRecords records) => this.records = records;

        public bool Give(Party party, string name, int count = 1)
        {
            if (records.Find(name) == null)
            {
                return false;
            }

            Thing there = party.Carried(name);
            if (there == null)
            {
                party.Things.Add(new Thing(records.Find(name).Name, count));
            }
            else
            {
                there.Count += count;
            }

            return true;
        }

        public int Take(Party party, string name, int count = 1)
        {
            Thing there = party.Carried(name);
            int taken = Math.Min(there?.Count ?? 0, count);
            if (taken > 0 && (there.Count -= taken) == 0)
            {
                party.Things.Remove(there);
            }

            return taken;
        }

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
