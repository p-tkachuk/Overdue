using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>
    /// Finds who is in the level by the names that scripts and dialogs have for him. Case never counts.
    /// </summary>
    internal sealed class Finder
    {
        private const string ENTRY = "sequence";
        private const string CLASS = "classname";
        private const string NAME = "targetname";

        // The places of the party, the leader first, and then whoever of them is free.
        private static readonly string[] PARTY = { "PlayerChar0", "PlayerChar1", "PlayerChar2" };
        private const string ANY_OF_PARTY = "PlayerCharX";

        private readonly Level level;
        private readonly PlayingScripts playing;

        public Finder(Level level, PlayingScripts playing)
        {
            this.level = level;
            this.playing = playing;
        }

        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        /// <summary>A word that the map has for it; null when there is none.</summary>
        public static string WordOf(Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string word) ? word : null;

        /// <summary>The entry of the dialogs that he has; null for none.</summary>
        public static string EntryOf(Entity entity) => WordOf(entity, ENTRY) ?? entity.Kind?.Sequence;

        /// <summary>His class; null for one without.</summary>
        public static string ClassOf(Entity entity) => entity.Kind?.Name ?? WordOf(entity, CLASS);

        /// <summary>Whether a name means a place in the party, and no entry.</summary>
        public static bool IsOfParty(string name) =>
            IsSame(name, ANY_OF_PARTY) || PARTY.Any(place => IsSame(name, place));

        /// <summary>The one with an entry, or in a place of the party; null for none.</summary>
        public Entity ByEntry(string name)
        {
            if (IsSame(name, ANY_OF_PARTY))
            {
                return Party().FirstOrDefault(one => one != null && !playing.HasForItself(one));
            }

            int place = Array.FindIndex(PARTY, one => IsSame(name, one));
            return place >= 0 ? Party().ElementAtOrDefault(place) : First(name, EntryOf);
        }

        public Entity ByNumber(int number) => level.Find(number);

        public Entity ByClass(string name) => First(name, ClassOf);

        /// <summary>
        /// The one whom a dialog means: by the name that the map gives him, or else like <see cref="ByEntry"/>.
        /// </summary>
        public Entity ByName(string name) => First(name, one => WordOf(one, NAME)) ?? ByEntry(name);

        private IEnumerable<Entity> Party() => level.Companions.Prepend(level.Leader);

        private Entity First(string name, Func<Entity, string> nameOf) =>
            name.Length == 0 ? null : level.Entities.FirstOrDefault(one => IsSame(nameOf(one), name));
    }
}
