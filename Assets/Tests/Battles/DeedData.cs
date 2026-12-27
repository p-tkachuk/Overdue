using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Battles;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Stands in for the game's data: made-up records, texts of effects, and texts to be shown.</summary>
    internal sealed class DeedData : IGameRecords, IThings, IGameTexts
    {
        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        /// <summary>What the party carries, one of each.</summary>
        public HashSet<string> Carried { get; } = new HashSet<string>();

        public IReadOnlyList<string> Differing => throw new NotSupportedException();

        /// <param name="pairs">Keys and values in turn.</param>
        public static Dictionary<string, string> Words(params string[] pairs)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int at = 0; at < pairs.Length; at += 2)
            {
                words[pairs[at]] = pairs[at + 1];
            }

            return words;
        }

        /// <param name="pairs">Keys and values in turn.</param>
        public GameRecord Add(string name, params string[] pairs) =>
            records[name] = new GameRecord(name, RecordKind.Object, Words(pairs));

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord record) ? record : null;

        public IReadOnlyList<Effect> Effects(string text) => text
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(one => one.Split('='))
            .Select(one => new Effect(
                one[0], one.Length > 1 ? float.Parse(one[1], CultureInfo.InvariantCulture) : 0f))
            .ToArray();

        public Slot? SlotOf(GameRecord thing) => thing.Is("type", "weapon") ? Slot.Weapon : Slot.Aux;

        /// <summary>The name of the text, and in brackets what is put into it.</summary>
        public string Text(string name, params object[] values) =>
            values.Length == 0 ? $"<{name}>" : $"<{name} {string.Join(" ", values)}>";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        /// <summary>One of each name that is here, which is gone then.</summary>
        public int Take(Party party, string name, int count = 1) => count == 1 && Carried.Remove(name) ? 1 : 0;

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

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
    }
}
