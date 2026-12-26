using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up kinds of bugs with their tables, and records of devices. What the bugs put out on the nodes, for each of
    /// their own nodes and before it is cut:
    ///
    /// <code>
    ///           each   white red  yellow green cyan blue purple   opposite
    /// MossBug     4     0    0.5  0.25   1.75  1.5  1    0.75     TarBug
    /// FernBug     4     1.75 0.25 0      1.5   1.25 0.75 0.5      ChalkBug
    /// SaltBug     8     0.25 0.75 0.5    0     1.75 1.25 1        SiltBug
    /// ClayBug     4     0.5  1    0.75   0.25  0    1.5  1.25     RustBug
    /// RustBug     6     1    1.5  1.25   0.75  0.5  0    1.75     ClayBug
    /// SiltBug     8     1.25 1.75 1.5    1     0.75 0.25 0        SaltBug
    /// ChalkBug    4     1.5  0    1.75   1.25  1    0.5  0.25     FernBug
    /// TarBug     10     0.75 1.25 1      0.5   0.25 1.75 1.5      MossBug
    /// </code>
    /// </summary>
    internal sealed class MadeUpBugs : IGameTexts, IGameRecords
    {
        public const int MOSS = 0;
        public const int FERN = 1;
        public const int SALT = 2;
        public const int CLAY = 3;
        public const int RUST = 4;
        public const int SILT = 5;
        public const int CHALK = 6;
        public const int TAR = 7;

        /// <summary>Devices with one slot, with two in the first row and one in the second, and with nine.</summary>
        public const string CRATE = "Crate";
        public const string RATTLING_CRATE = "Rattling Crate";
        public const string RACK = "Rack";

        /// <summary>A device with bugs of its own.</summary>
        public const string SEALED_CRATE = "Sealed Crate";
        public const string KETTLE = "Copper Kettle";

        private const int BYTES_OF_A_KIND = 32;
        private const int NO_OPPOSITE = 17;

        private static readonly string[] NAMES =
        {
            "MossBug", "FernBug", "SaltBug", "ClayBug", "RustBug", "SiltBug", "ChalkBug", "TarBug", "Nobody8",
            "Nobody9",
            "Nobody10", "Nobody11", "Nobody12", "Nobody13", "Nobody14", "AnyBug",
        };

        private static readonly string[] CODES =
        {
            "itch", "doze", "drip", "sink", "rasp", "blur", "pale", "glue", "a", "b", "c", "d", "e", "f", "g", "any",
        };

        private static readonly int[] COLOURS = { 3, 0, 6, 1, 7, 2, 5, 4, 6, 6, 6, 0, 4, 2, 9, 9 };
        private static readonly int[] OUTPUTS = { 4, 4, 8, 4, 6, 8, 4, 10, 8, 8, 8, 12, 12, 12, 64, 4 };
        private static readonly byte[] COLUMNS = { 3, 5, 0, 6, 1, 7, 2 };

        // The lines 0 to 5 go round, from red to yellow and so on, and 6 to 11 go out from the middle.
        private static readonly byte[] LINE_ORDER = { 6, 0, 7, 2, 8, 4, 9, 1, 10, 3, 11, 5 };
        private static readonly byte[] LINE_ENDS =
            { 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 1, 0, 1, 0, 2, 0, 3, 0, 4, 0, 5, 0, 6 };

        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public MadeUpBugs()
        {
            Tables["Bugs"] = Enumerable.Range(0, Bug.KINDS).SelectMany(BytesOfKind).ToArray();
            Tables["NodeColumns"] = COLUMNS.SelectMany(one => new byte[] { one, 9, 9, 9, 9, 9, 9, 9 }).ToArray();
            Tables["NodeMultipliers"] = Enumerable.Range(0, 64)
                .SelectMany(at => BitConverter.GetBytes((at / 8 * 3 + at % 8 * 5) % 8 * 0.25f)).ToArray();
            Tables["LineOrder"] = LINE_ORDER.ToArray();
            Tables["LineEnds"] = Enumerable.Range(0, 12)
                .SelectMany(line => new byte[] { LINE_ENDS[line * 2], LINE_ENDS[line * 2 + 1], 7, 7 }).ToArray();

            Add(CRATE, "mystech", ("Function1a", "open"));
            Add(RATTLING_CRATE, "mystech", ("Function1a", "open"), ("Function1b", "open"), ("Function2a", "Open"));
            Add(RACK, "mystech", "1a 1b 1c 2a 2b 2c 3a 3b 3c".Split(' ')
                .Select(one => ("Function" + one, "open")).ToArray());
            Add(SEALED_CRATE, "mystech", ("Function1a", "MossBug, green,white, Yellow"), ("HexNodeGreen", "FernBug, 7"),
                ("HexNodeWhite", "mossbug,1"), ("hardcoded", "1"));
            Add(KETTLE, "weapon", ("Function1a", "open"));
            Add(BugBox.PETAL, "special");
        }

        public Dictionary<string, byte[]> Tables { get; } = new Dictionary<string, byte[]>();

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public IReadOnlyCollection<GameRecord> All => records.Values;

        public void Add(string name, string type, params (string Key, string Value)[] values)
        {
            var written = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["type"] = type };
            foreach ((string key, string value) in values)
            {
                written.Add(key, value);
            }

            records[name] = new GameRecord(name, type == "mystech" ? RecordKind.Mystech : RecordKind.Object, written);
        }

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord found) ? found : null;

        public string Text(string name, params object[] values) =>
            Named("BugName", NAMES, name) ?? Named("BugCode", CODES, name) ?? "#" + name;

        public bool HasText(string name) => !Text(name).StartsWith("#", StringComparison.Ordinal);

        public byte[] Table(string name) => Tables.TryGetValue(name, out byte[] table) ? table : Array.Empty<byte>();

        private static string Named(string start, string[] texts, string name) =>
            name.StartsWith(start, StringComparison.Ordinal) && int.TryParse(name.Substring(start.Length), out int at)
                && at < texts.Length ? texts[at] : null;

        // The bytes that mean nothing to this part have something else.
        private static byte[] BytesOfKind(int kind)
        {
            byte[] bytes = Enumerable.Repeat((byte)0x5B, BYTES_OF_A_KIND).ToArray();
            bytes[15] = (byte)COLOURS[kind];
            bytes[24] = (byte)(kind <= TAR ? TAR - kind : NO_OPPOSITE);
            BitConverter.GetBytes(OUTPUTS[kind]).CopyTo(bytes, 28);
            return bytes;
        }
    }
}
