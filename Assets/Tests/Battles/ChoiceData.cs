using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the game's data: made-up records, texts, and two MysTech devices: the Charm, which only Oda can
    /// have, and the Bangle for Tam.
    /// </summary>
    internal sealed class ChoiceData : IGameRecords, IThings, IGameTexts, IDevices, ISpells
    {
        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        private readonly Device charm = Empty();
        private readonly Device bangle = Empty();

        /// <summary>The rows of the Charm.</summary>
        public List<SpellRow> SpellRows { get; } = new List<SpellRow>();

        /// <summary>For each row of the Charm its powers.</summary>
        public Dictionary<int, SpellPower[]> SpellPowers { get; } = new Dictionary<int, SpellPower[]>();

        /// <summary>The rows of the Bangle.</summary>
        public List<SpellRow> BangleRows { get; } = new List<SpellRow> { new SpellRow(0, "Glow", true) };

        /// <summary>The powers of every row of the Bangle.</summary>
        public SpellPower[] BanglePowers { get; set; } = new SpellPower[0];

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public IReadOnlyList<string> Differing => throw new NotSupportedException();

        /// <param name="pairs">Such as "a=1 b=2 c".</param>
        public static Dictionary<string, string> Words(string pairs)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string pair in pairs.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split(new[] { '=' }, 2);
                words[parts[0]] = parts.Length > 1 ? parts[1] : string.Empty;
            }

            return words;
        }

        public static SpellPower Power(int times, int cost, SpellLack lack = SpellLack.Nothing) =>
            new SpellPower(times, new Spell(0, 1, cost, 1, "Spark", new int[0]), $"x{times}", lack);

        /// <param name="pairs">As <see cref="Words"/> has them.</param>
        public GameRecord Add(string name, string pairs) =>
            records[name] = new GameRecord(name, RecordKind.Object, Words(pairs));

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord record) ? record : null;

        public IReadOnlyList<Effect> Effects(string text) => (text ?? string.Empty)
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(one => one.Split(':'))
            .Select(one => new Effect(
                one[0], one.Length > 1 ? float.Parse(one[1], CultureInfo.InvariantCulture) : 0f))
            .ToArray();

        public Slot? SlotOf(GameRecord thing) => thing.Is("type", "weapon") ? Slot.Weapon : Slot.Aux;

        public string ShownName(Thing thing) => $"the {thing.Name}";

        public Device Look(Thing thing) =>
            thing.Name == "Charm" ? charm : thing.Name == "Bangle" ? bangle : null;

        /// <summary>The name of the text, and behind it what is put into it.</summary>
        public string Text(string name, params object[] values) => string.Join(", ", values.Prepend(name));

        public bool HasText(string name) => true;

        public IReadOnlyList<SpellRow> Rows(Device device, Member user) =>
            IsCharm(device, user) ? SpellRows : BangleRows;

        public IReadOnlyList<SpellPower> Powers(Device device, int row, Member user) =>
            !IsCharm(device, user) ? BanglePowers
                : SpellPowers.TryGetValue(row, out SpellPower[] powers) ? powers : new SpellPower[0];

        public Spell Look(Device device, int row, int times) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOn(Spell spell, GameRecord target, bool isFriend, float factor) =>
            throw new NotSupportedException();

        public DeviceBars Bars(Device device) => throw new NotSupportedException();

        public float Affinity(Device device, Member user) => throw new NotSupportedException();

        public float? Worth(Device device, Member user) => throw new NotSupportedException();

        public byte[] Table(string name) => throw new NotSupportedException();

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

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

        private static Device Empty() => new Device(
            new Bug?[7], new DeviceSlot[Device.ROWS * Device.COLUMNS], default);

        private bool IsCharm(Device device, Member user) =>
            device == charm && user.Name == "Oda" || (device == bangle && user.Name == "Tam"
                ? false : throw new ArgumentException("Not his device."));
    }
}
