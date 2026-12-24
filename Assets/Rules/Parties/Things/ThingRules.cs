using System;
using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Parties
{
    /// <summary>
    /// The rules of things, as the rest of the program calls them. What is missing does nothing here, so that the
    /// classes behind need not ask.
    /// </summary>
    internal sealed class ThingRules : IThings
    {
        private readonly IGameRecords records;
        private readonly EffectTexts effects;
        private readonly Goods goods;
        private readonly Gear gear;
        private readonly BestGear best;
        private readonly Tastes tastes;
        private readonly Uses uses;

        public ThingRules(IGameRecords records, EffectTexts effects, MemberFigures figures)
        {
            this.records = records;
            this.effects = effects;
            goods = new Goods(records);
            gear = new Gear(records, goods, figures);
            best = new BestGear(records, effects, goods, gear);
            tastes = new Tastes(records, effects);
            uses = new Uses(records, effects, goods);
        }

        public bool Give(Party party, string name, int count = 1)
        {
            GameRecord record = records.Find(name);
            if (party == null || record == null)
            {
                return false;
            }

            goods.Give(party, record, count);
            return true;
        }

        public int Take(Party party, string name, int count = 1) =>
            party == null || name == null ? 0 : goods.Take(party, name, count);

        public void Sort(Party party)
        {
            if (party != null)
            {
                goods.Sort(party);
            }
        }

        public string ShownName(Thing thing) => thing == null ? null : goods.ShownName(thing);

        public IReadOnlyList<Effect> Effects(string text) => effects.Read(text);

        public IReadOnlyList<Effect> EffectsOf(Member member) =>
            member == null ? Array.Empty<Effect>() : effects.Of(member);

        public Slot? SlotOf(GameRecord thing) => Slots.Of(thing);

        public bool CanWear(Member member, GameRecord thing) =>
            member != null && thing != null && Gear.CanWear(member, thing);

        public bool PutOn(Party party, Member member, Thing carried) =>
            party != null && member != null && carried != null && gear.PutOn(party, member, carried);

        public void TakeOff(Party party, Member member, Thing worn)
        {
            if (party != null && member != null && worn != null)
            {
                gear.TakeOff(party, member, worn);
            }
        }

        public Member With(Member member, Thing off, Thing on) => member == null ? null : gear.With(member, off, on);

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice)
        {
            if (party != null && member != null)
            {
                best.PutOn(party, member, worthOfDevice ?? (_ => null));
            }
        }

        public Liking Likes(Member member, GameRecord thing) =>
            member == null || thing == null ? default : tastes.Of(member, thing);

        public Usability CanUse(Member member, GameRecord thing) =>
            member == null || thing == null ? default : uses.Of(member, thing);

        public bool Use(Party party, Member member, string name, out string entry)
        {
            entry = null;
            return party != null && member != null && uses.Use(party, member, name, out entry);
        }

        public bool Affect(Member member, IEnumerable<Effect> effects) =>
            member != null && effects != null && Uses.Affect(member, effects);

        public void AddNrg(Member member, float amount)
        {
            if (member != null)
            {
                Uses.AddNrg(member, amount);
            }
        }

        public void SetShields(Member member, int shields)
        {
            if (member != null)
            {
                member.Shields = Limits.Between(shields, member.MostShields);
            }
        }
    }
}
