using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Overdue.Battles;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the game's data: made-up records, texts to be shown, and which scripts are there.
    /// </summary>
    internal sealed class CastData : IGameRecords, IThings, IGameTexts, IGameFiles
    {
        private const string FOLDER = "scripts/", ENDING = ".s";

        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The names of the scripts that are there, without their folder and ending.</summary>
        public HashSet<string> Scripts { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "mystech/m1fx_poison-01", "mystech/m1fx_poison-02", "mystech/m1fx_poison-03", "mystech/m1fx_poison-04",
            "mystech/m1fx_poison+01", "mystech/m1fx_poison-01_secondary", "mystech/m1fx_poison+01_secondary",
            "mystech/m1fx_burn-01_secondary", "mystech/m2fx_poison", "mystech/m2fx_burn", "mystech/m2fx_hexc",
            "mystech/amb_burn", "mystech/amb_poison", "mystech/amb_psyslave", "mystech/amb_nuts",
            "mystech/amb_freeze", "mystech/amb_winky", "mystech/amb_slow", "mystech/amb_firefury",
            "mystech/amb_stealth",
        };

        public IReadOnlyCollection<GameRecord> All => throw new NotSupportedException();

        public IReadOnlyList<string> Differing => throw new NotSupportedException();

        public string Folder => throw new NotSupportedException();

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

        public Slot? SlotOf(GameRecord thing) => thing.Is("type", "mystech") ? Slot.Mystech : Slot.Weapon;

        /// <summary>The name of the text, and in brackets what is put into it.</summary>
        public string Text(string name, params object[] values) =>
            values.Length == 0 ? $"<{name}>" : $"<{name} {string.Join(" ", values)}>";

        public bool HasText(string name) => true;

        public bool TryRead(string path, out byte[] file)
        {
            bool isThere = path.StartsWith(FOLDER, StringComparison.OrdinalIgnoreCase)
                && path.EndsWith(ENDING, StringComparison.OrdinalIgnoreCase)
                && Scripts.Contains(path.Substring(FOLDER.Length, path.Length - FOLDER.Length - ENDING.Length));
            file = isThere ? Encoding.ASCII.GetBytes(path) : null;
            return isThere;
        }

        public IReadOnlyList<string> List(string folder, string ending) => Scripts
            .Select(name => FOLDER + name + ENDING)
            .Where(path => string.Equals(
                path.Substring(0, path.LastIndexOf('/')), folder.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            .Where(path => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();

        public byte[] Table(string name) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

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
