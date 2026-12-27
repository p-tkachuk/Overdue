using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Stands in for the rules of things: texts of effects, and where something is worn.</summary>
    internal sealed class StageThings : IThings
    {
        private readonly IGameRecords records;

        public StageThings(IGameRecords records) => this.records = records;

        public IReadOnlyList<Effect> Effects(string text) => text
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(one => one.Split('='))
            .Select(one => new Effect(
                one[0], one.Length > 1 ? float.Parse(one[1], CultureInfo.InvariantCulture) : 0f))
            .ToArray();

        public IReadOnlyList<Effect> EffectsOf(Member member) =>
            member.Worn.SelectMany(one => Effects(records.Find(one.Name).Text("effect"))).ToArray();

        public Slot? SlotOf(GameRecord thing) =>
            thing.Is("type", "weapon") ? Slot.Weapon : thing.Is("type", "shield") ? Slot.Shield : (Slot?)Slot.Aux;

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) =>
            throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();
    }
}
