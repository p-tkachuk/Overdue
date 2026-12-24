using System;
using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Records written in a test's own words.</summary>
    internal sealed class MadeUpRecords : IGameRecords
    {
        private readonly Dictionary<string, GameRecord> records =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<GameRecord> All => records.Values;

        public GameRecord Find(string name) =>
            name != null && records.TryGetValue(name, out GameRecord found) ? found : null;

        /// <param name="words">Keys and values by turns.</param>
        public void Add(RecordKind kind, string name, params string[] words)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < words.Length; index += 2)
            {
                values.Add(words[index], words[index + 1]);
            }

            records[name] = new GameRecord(name, kind, values);
        }
    }
}
