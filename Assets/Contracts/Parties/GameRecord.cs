using System;
using System.Collections.Generic;
using Overdue.Basics;

namespace Overdue.Parties
{
    /// <summary>
    /// The records of the game's data: things, monsters, characters, quests and levels. Kept by the part Parties; asked
    /// by every part that goes by one. Read once, when the first one is asked for. May be asked from any thread.
    /// </summary>
    public interface IGameRecords
    {
        IReadOnlyCollection<GameRecord> All { get; }

        /// <summary>The record of a name, which counts without case; null for none, and for a null name.</summary>
        GameRecord Find(string name);
    }

    /// <summary>One record: a kind, a name, and values by their keys. Nobody changes it.</summary>
    public sealed class GameRecord
    {
        private readonly IReadOnlyDictionary<string, string> values;

        /// <param name="values">
        /// Each value as it is written, without the marks around a text. The dictionary has to find keys without case.
        /// </param>
        public GameRecord(string name, RecordKind kind, IReadOnlyDictionary<string, string> values)
        {
            Name = name;
            Kind = kind;
            this.values = values;
        }

        /// <summary>As the data writes it.</summary>
        public string Name { get; }

        public RecordKind Kind { get; }

        public IEnumerable<string> Keys => values.Keys;

        public bool Has(string key) => values.ContainsKey(key);

        /// <summary>A value as text; an empty one without the key.</summary>
        public string Text(string key) => values.TryGetValue(key, out string value) ? value : string.Empty;

        /// <summary>Whether a value is this word. Case does not count.</summary>
        public bool Is(string key, string word) => string.Equals(Text(key), word, StringComparison.OrdinalIgnoreCase);

        /// <summary>A whole number; a fraction is cut off.</summary>
        /// <param name="otherwise">What there is without the key.</param>
        public int Whole(string key, int otherwise = 0) => Has(key) ? (int)LeadingNumber.Of(Text(key)) : otherwise;

        /// <param name="otherwise">What there is without the key.</param>
        public float Number(string key, float otherwise = 0f) =>
            Has(key) ? (float)LeadingNumber.Of(Text(key)) : otherwise;
    }

    public enum RecordKind
    {
        Object,
        Monster,
        Npc,
        Mystech,
        Quest,
        Level,
    }
}
