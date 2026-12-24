using System;
using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// The words of an entity: those that somebody wrote about it, and for some a few changes. What was written is
    /// never changed itself.
    /// </summary>
    internal static class EntityWords
    {
        // An entry of the dialogs that all doors share.
        private const string SEQUENCE_OF_DOORS = "9999:9999";

        /// <summary>The words of a thing of the map.</summary>
        /// <param name="words">What the map writes.</param>
        /// <param name="name">The class.</param>
        /// <param name="kind">Null for one that the table does not have.</param>
        public static IReadOnlyDictionary<string, string> Of(
            IReadOnlyDictionary<string, string> words, string name, EntityKind kind)
        {
            if (kind?.Nature == Nature.Member)
            {
                return OfMember(words, kind);
            }

            bool isNameless = !words.Has(MapKeys.NAME) && !words.Has(MapKeys.SEQUENCE);
            return MapClasses.IsDoor(name) && isNameless ? OfNamelessDoor(words) : words;
        }

        /// <summary>The words of the one who leads the party.</summary>
        /// <param name="name">The class, as whoever sends him in writes it.</param>
        public static IReadOnlyDictionary<string, string> OfLeader(string name, EntityKind kind) =>
            OfNew(new Dictionary<string, string> { [MapKeys.CLASS] = name }, kind);

        /// <summary>
        /// The words of one who is made while the level runs. A member can be given an empty entry of the dialogs, and
        /// then has none.
        /// </summary>
        /// <param name="words">By keys in any case.</param>
        /// <param name="kind">Null for one that the table does not have.</param>
        public static IReadOnlyDictionary<string, string> OfNew(
            IReadOnlyDictionary<string, string> words, EntityKind kind)
        {
            Dictionary<string, string> own = Copy(words);
            if (kind?.Sequence != null)
            {
                own.TryAdd(MapKeys.SEQUENCE, kind.Sequence);
            }

            return own;
        }

        /// <summary>The same words, found by their keys in any case.</summary>
        public static Dictionary<string, string> Copy(IReadOnlyDictionary<string, string> words)
        {
            var copy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> word in words)
            {
                copy[word.Key] = word.Value;
            }

            return copy;
        }

        // Nothing in the map can call one who can be in the party.
        private static IReadOnlyDictionary<string, string> OfMember(
            IReadOnlyDictionary<string, string> words, EntityKind kind)
        {
            Dictionary<string, string> own = Copy(words);
            own.Remove(MapKeys.NAME);
            if (!own.Has(MapKeys.SEQUENCE) && kind.Sequence != null)
            {
                own[MapKeys.SEQUENCE] = kind.Sequence;
            }

            return own;
        }

        private static IReadOnlyDictionary<string, string> OfNamelessDoor(IReadOnlyDictionary<string, string> words)
        {
            Dictionary<string, string> own = Copy(words);
            own[MapKeys.SEQUENCE] = SEQUENCE_OF_DOORS;
            return own;
        }
    }
}
