using System;
using System.Collections.Generic;

namespace Overdue.Parties
{
    /// <summary>
    /// Reads the records of one text: a line such as "#object Lamp" for each, and behind it its values between
    /// braces. What does not fit is passed over.
    /// </summary>
    internal sealed class RecordReader
    {
        private const char RECORD = '#';
        private const char OPEN = '{';
        private const char CLOSE = '}';
        private const char QUOTE = '"';

        private static readonly char[] LINE_ENDS = { '\r', '\n' };
        private static readonly char[] BLANKS = { ' ', '\t' };

        private readonly List<GameRecord> records = new List<GameRecord>();

        // Those of the record that began last; null before the first one and after its end.
        private Dictionary<string, string> values;

        // Whether the lines are values, as they are between the braces.
        private bool isOpen;

        private RecordReader()
        {
        }

        /// <summary>The records in their order. Two can have the same name.</summary>
        public static IReadOnlyList<GameRecord> Read(string text)
        {
            var reader = new RecordReader();
            foreach (string line in Remarks.Remove(text).Split(LINE_ENDS, StringSplitOptions.RemoveEmptyEntries))
            {
                reader.ReadLine(line);
            }

            return reader.records;
        }

        private void ReadLine(string line)
        {
            if (line[0] == RECORD)
            {
                Begin(line);
                return;
            }

            string text = line.Trim(BLANKS);
            if (values == null || text.Length == 0)
            {
                return;
            }

            if (text[0] == OPEN)
            {
                isOpen = true;
            }
            else if (isOpen && text[0] == CLOSE)
            {
                values = null;
            }
            else if (isOpen)
            {
                AddValue(text);
            }
        }

        private void Begin(string line)
        {
            int at = 1;
            RecordKind? kind = KindOf(NextWord(line, ref at));
            string name = line.Substring(at).Trim(BLANKS);
            if (kind == null || name.Length == 0)
            {
                return;
            }

            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            isOpen = false;
            records.Add(new GameRecord(name, kind.Value, values));
        }

        private static RecordKind? KindOf(string word) => word.ToLowerInvariant() switch
        {
            "object" => RecordKind.Object,
            "monster" => RecordKind.Monster,
            "npc" => RecordKind.Npc,
            "mystech" => RecordKind.Mystech,
            "quest" => RecordKind.Quest,
            "level" => RecordKind.Level,
            _ => null,
        };

        private void AddValue(string line)
        {
            int at = 0;
            string key = NextWord(line, ref at);
            string value = NextWord(line, ref at).ToLowerInvariant() switch
            {
                "string" => TextOf(line),
                "file" => TextOf(line),
                "int" => NumberOf(line, at),
                "float" => NumberOf(line, at),
                _ => null,
            };
            if (value != null)
            {
                // The first one of a key counts.
                values.TryAdd(key, value);
            }
        }

        // From the first mark to the last, as a text can have marks in it; null without two of them.
        private static string TextOf(string line)
        {
            int first = line.IndexOf(QUOTE);
            int last = line.LastIndexOf(QUOTE);
            return first < last ? line.Substring(first + 1, last - first - 1) : null;
        }

        private static string NumberOf(string line, int at)
        {
            string word = NextWord(line, ref at);
            return word.Length > 0 ? word : null;
        }

        // Moves behind the word; an empty one at the end of the line.
        private static string NextWord(string line, ref int at)
        {
            while (at < line.Length && IsBlank(line[at]))
            {
                at++;
            }

            int start = at;
            while (at < line.Length && !IsBlank(line[at]))
            {
                at++;
            }

            return line.Substring(start, at - start);
        }

        private static bool IsBlank(char letter) => Array.IndexOf(BLANKS, letter) >= 0;
    }
}
