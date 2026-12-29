using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the rules of MysTech, for blows and for what effects do. The spell puts 5.9 of "poison" on others,
    /// which harms by as much, and 7.9 of "boon" on friends, which gives health. "cleanse" takes all from somebody.
    /// </summary>
    internal sealed class CastMagic : ISpells, IDevices, IBugs, IBlows, IFighterEffects
    {
        private readonly List<string> diary;

        public CastMagic(List<string> diary) => this.diary = diary;

        /// <summary>That of every row; null for none.</summary>
        public Spell Spell { get; set; } = new Spell(0, 9, 20, 3, "Spite", new int[0]);

        public IReadOnlyList<BugKind> Kinds { get; } = new[] { "poison", "burn", "hexe", "zz" }
            .Select(code => new BugKind(code, code, null, 1)).ToArray();

        /// <summary>Whether it reaches several.</summary>
        public bool HasArea { get; set; }

        /// <summary>What it puts on somebody instead, by the name of his record.</summary>
        public Dictionary<string, Effect[]> Given { get; } = new Dictionary<string, Effect[]>();

        /// <summary>The name of an effect that never counts as done.</summary>
        public string Refused { get; set; }

        /// <summary>The device is the only thing that has something inside.</summary>
        public Device Look(Thing thing) => thing?.Name == "Humbler"
            ? new Device(
                new Bug?[Bug.NODES], new DeviceSlot[Device.ROWS * Device.COLUMNS], DeviceState.Ready) : null;

        public Spell Look(Device device, int row, int times)
        {
            diary.Add($"row {row} times {times}");
            return device == null ? null : Spell;
        }

        public IReadOnlyList<Effect> EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor)
        {
            diary.Add($"ask for {target.Name}{(isFriend ? " friend" : string.Empty)} {factor}");
            if (!Given.TryGetValue(target.Name, out Effect[] effects))
            {
                effects = new[] { isFriend ? new Effect("boon", 7.9f) : new Effect("poison", 5.9f) };
            }

            return HasArea ? effects.Append(new Effect("sphere", 300f)).ToArray() : effects;
        }

        public float FactorOf(Story story, Fighter by) => by.Number == 100 ? 1.5f : 1f;

        public void Hurt(Fighter who, float damage) =>
            who.Member.Health = Math.Min(Math.Max(0f, who.Member.Health - damage), who.Member.MostHealth);

        /// <summary>Those come back that count as done; the reach of a spell is not among them.</summary>
        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts)
        {
            Effect[] real = effects.Where(one => one.Name != "sphere").ToArray();
            diary.Add($"put {string.Join(",", real.Select(one => one.Name))} on {on.Member.Name}"
                + (lasts ? " lasts" : string.Empty));
            if (real.Any(one => one.Name == "cleanse"))
            {
                on.Effects.Clear();
            }

            foreach (Effect boon in real.Where(one => one.Name == "boon" && !on.IsDead))
            {
                on.Member.Health = Math.Min(on.Member.MostHealth, on.Member.Health + boon.Amount);
            }

            return real.Where(one => one.Name != Refused).ToArray();
        }

        public float HarmOf(IReadOnlyList<Effect> effects) =>
            effects.Where(one => one.Name == "poison").Sum(one => one.Amount);

        public IReadOnlyList<SpellRow> Rows(Device device, Member user) => throw new NotSupportedException();

        public IReadOnlyList<SpellPower> Powers(Device device, int row, Member user) =>
            throw new NotSupportedException();

        public DeviceBars Bars(Device device) => throw new NotSupportedException();

        public float Affinity(Device device, Member user) => throw new NotSupportedException();

        public float? Worth(Device device, Member user) => throw new NotSupportedException();

        public bool IsFixed(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Thing> ForBench(Party party) => throw new NotSupportedException();

        public Thing HolderOf(Party party, BoxedBug bug) => throw new NotSupportedException();

        public Seating CanPut(Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public Seating Put(Story story, Thing device, Seat seat, BoxedBug bug) => throw new NotSupportedException();

        public void TakeOut(Story story, Thing device, Seat seat) => throw new NotSupportedException();

        public bool Free(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Empty(Story story, Thing device) => throw new NotSupportedException();

        public void SetOpen(Story story, Thing device, int row, int column, bool isOpen) =>
            throw new NotSupportedException();

        public void AddInsides(Story story) => throw new NotSupportedException();

        public int? KindOf(string name) => throw new NotSupportedException();

        public float Multiplier(Bug bug, int node) => throw new NotSupportedException();

        public int Output(Bug bug, int node) => throw new NotSupportedException();

        public IReadOnlyList<BugLine> Lines(Bug bug) => throw new NotSupportedException();

        public bool Catch(Story story, int kind, int count, float spread) => throw new NotSupportedException();

        public void AddPetal(Story story) => throw new NotSupportedException();

        public Feeding Feed(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Release(Story story, BoxedBug bug) => throw new NotSupportedException();

        public BoxedBug Add(Story story, Bug bug) => throw new NotSupportedException();

        public bool Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();

        public void Read(byte[] block, BugBox box) => throw new NotSupportedException();

        public byte[] Write(BugBox box) => throw new NotSupportedException();

        public float Chance(Story story, Fighter by, Fighter at, Blow blow) => throw new NotSupportedException();

        public BlowResult Strike(Story story, Fighter by, Fighter at, Blow blow) => throw new NotSupportedException();

        public float Damage(Story story, Fighter by, Fighter at, Blow blow) => throw new NotSupportedException();

        public void TakeOff(Fighter from, string effect) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();
    }
}
