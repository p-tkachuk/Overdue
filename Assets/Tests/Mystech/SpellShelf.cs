using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up tables, names and records for <see cref="Mystech.ISpells"/>. The grades and what they begin with:
    ///
    /// <code>
    /// grade      1     2     3     4     5     6     leads to
    /// strength   3     20    100   500   900   2000  9000
    /// amount     24    560   1076  1890  4000  6890  10560
    /// </code>
    ///
    /// How far a member can go with a bug, and what the colour of who is hit makes of an amount:
    ///
    /// <code>
    ///            red yellow green cyan blue purple white   red   yellow green cyan  blue  purple white black
    /// red        1   3      2     4    3    1      2       1     1.5    0.5   0.25  1     2      0.75  1.25
    /// yellow     4   2      1     3    2    4      3       0.5   1      1.25  1.5   0.25  0.75   2     1
    /// white      3   4      4     2    1    3      4       2     0.25   1     0.75  1.25  0.5    1.5   0.5
    /// </code>
    /// </summary>
    internal sealed class SpellShelf : IGameTexts, IGameRecords
    {
        public const string GRADES = "Mystech Effect Energy Levels";
        public const string DAMAGES = "Mystech Damage Balance";

        /// <summary>Members by their colour, and one without.</summary>
        public const string RUBY = "Ruby";
        public const string AMBER = "Amber";
        public const string IVORY = "Ivory";
        public const string GLASS = "Glass";

        private const int NOT_FOR_YOU = 77;

        private static readonly int[] STRENGTHS = { 3, 20, 100, 500, 900, 2000, 9000 };
        private static readonly int[] LEVELS = { 2, 14, 20, 27, 40, 53, 66 };

        // Row by row, seven colours of a member and as many of a bug. The rows and columns are not alike.
        private static readonly int[] LIMITS =
        {
            1, 3, 2, 4, 3, 1, 2,
            4, 2, 1, 3, 2, 4, 3,
            2, 4, 3, 1, 4, 2, 1,
            3, 1, 4, 2, 1, 3, 4,
            4, 3, 1, 4, 2, 1, 3,
            2, 1, 3, 4, 1, 3, 2,
            3, 4, 4, 2, 1, 3, 4,
        };

        private static readonly float[] DEFENDERS =
        {
            1f, 1.5f, 0.5f, 0.25f, 1f, 2f, 0.75f, 1.25f,
            0.5f, 1f, 1.25f, 1.5f, 0.25f, 0.75f, 2f, 1f,
            1.5f, 0.75f, 2f, 1f, 0.5f, 1.25f, 0.25f, 1.75f,
            1.75f, 2f, 1f, 0.5f, 1.5f, 1f, 1.25f, 0.75f,
            0.75f, 1.25f, 1.5f, 2f, 1.75f, 0.25f, 1f, 0.5f,
            1.25f, 0.5f, 0.75f, 1f, 2f, 1.5f, 1.75f, 0.25f,
            2f, 0.25f, 1f, 0.75f, 1.25f, 0.5f, 1.5f, 0.5f,
            9f, 9f, 9f, 9f, 9f, 9f, 9f, 9f,
        };

        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public SpellShelf()
        {
            // The last row ends with its seventh number.
            Tables["ColorLevels"] = Enumerable.Range(0, 55)
                .SelectMany(at => BitConverter.GetBytes(at % 8 == 7 ? NOT_FOR_YOU : LIMITS[at / 8 * 7 + at % 8]))
                .ToArray();
            Tables["DefenderMultipliers"] = DEFENDERS.SelectMany(BitConverter.GetBytes).ToArray();
            Add(GRADES, STRENGTHS.Select((one, at) => ($"output_{at + 1}", one.ToString())).ToArray());
            Add(DAMAGES, LEVELS.Select((_, at) => ($"damage_{at + 1}", "Meadow " + (at + 1))).ToArray());
            for (int at = 0; at < LEVELS.Length; at++)
            {
                Add("Meadow " + (at + 1), ("masterlevel", LEVELS[at].ToString()));
            }

            Add(RUBY, ("color", "red"));
            Add(AMBER, ("color", "Yellow"));
            Add(IVORY, ("color", "white"));
            Add(GLASS, ("weight", "3"));
        }

        public Dictionary<string, byte[]> Tables { get; } = new Dictionary<string, byte[]>();

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public IReadOnlyCollection<GameRecord> All => records.Values;

        /// <summary>Adds a record. One that has the name already goes.</summary>
        public GameRecord Add(string name, params (string Key, string Value)[] values) =>
            records[name] = new GameRecord(name, RecordKind.Monster, values.ToDictionary(
                one => one.Key, one => one.Value, StringComparer.OrdinalIgnoreCase));

        public void Remove(string name) => records.Remove(name);

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord found) ? found : null;

        /// <summary>"kind 2 at 4" for the name of kind 2 at grade 4.</summary>
        public string Text(string name, params object[] values)
        {
            string[] parts = name.Replace("FunctionName", string.Empty).Split('.');
            return name.StartsWith("FunctionName", StringComparison.Ordinal) && parts.Length == 2
                && int.TryParse(parts[0], out int kind) && int.TryParse(parts[1], out int grade) && grade < 6
                ? $"kind {kind} at {grade + 1}"
                : "#" + name;
        }

        public bool HasText(string name) => !Text(name).StartsWith("#", StringComparison.Ordinal);

        public byte[] Table(string name) => Tables.TryGetValue(name, out byte[] table) ? table : Array.Empty<byte>();
    }
}
