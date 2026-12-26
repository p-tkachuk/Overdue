using System;
using System.Numerics;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>Finds whom or what a text means that a window or a line gives for an end of the view.</summary>
    internal sealed class ViewNames
    {
        private const string NAME = "targetname";
        private const string SEQUENCE = "sequence";
        private const string CLASS = "classname";
        private const string CLASS_OF_MEMBER = "character_";
        private const string PARTY = "playerchar";
        private const string LEADER = PARTY + "0";
        private const string FIRST_COMPANION = PARTY + "1";
        private const string SECOND_COMPANION = PARTY + "2";

        // A name that begins like this means that there is to be nobody.
        private const string NOBODY = "null";

        // A text of so many words is a place.
        private const int NUMBERS_OF_PLACE = 3;

        private const int WORLD = 0;

        private readonly Level level;

        public ViewNames(Level level)
        {
            this.level = level;
        }

        /// <param name="end">A missing one for a text that says that there is to be none.</param>
        /// <returns>False when nobody is there of that name.</returns>
        public bool TryFind(string text, out ViewEnd end)
        {
            string[] words = (text ?? string.Empty).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= NUMBERS_OF_PLACE)
            {
                end = PlaceOf(LeadingNumber.Of(words[0]), LeadingNumber.Of(words[1]), LeadingNumber.Of(words[2]));
                return true;
            }

            bool isNobody = IsNobody(text);
            end = new ViewEnd(isNobody ? null : Find(text));
            return isNobody || !end.IsMissing;
        }

        /// <summary>Whether a text says that there is to be no end.</summary>
        public static bool IsNobody(string text) =>
            string.IsNullOrEmpty(text) || text.StartsWith(NOBODY, StringComparison.OrdinalIgnoreCase);

        public static ViewEnd PlaceOf(double x, double y, double z) =>
            new ViewEnd(new Vector3(ViewMath.Usable(x), ViewMath.Usable(y), ViewMath.Usable(z)));

        /// <summary>
        /// The end that is an entity, by its number. The world is none, and there is nobody for a number without one.
        /// </summary>
        /// <returns>False when nobody is there.</returns>
        public bool TryFind(double number, out ViewEnd end)
        {
            int whole = (int)ViewMath.Usable(number);
            end = new ViewEnd(whole == WORLD ? null : level.Find(whole));
            return !end.IsMissing;
        }

        /// <summary>The word by which a line or a window would find somebody; empty when he has none.</summary>
        public static string NameOf(Entity entity)
        {
            string name = WordOf(entity, NAME);
            return name.Length > 0 ? name : WordOf(entity, SEQUENCE);
        }

        private Entity Find(string name)
        {
            if (name.StartsWith(PARTY, StringComparison.OrdinalIgnoreCase))
            {
                return FindInParty(name);
            }

            return Find(CLASS, CLASS_OF_MEMBER + name) ?? Find(NAME, name) ?? Find(SEQUENCE, name);
        }

        private Entity FindInParty(string name) =>
            Is(name, LEADER) ? level.Leader
            : Is(name, FIRST_COMPANION) ? level.Companions[0]
            : Is(name, SECOND_COMPANION) ? level.Companions[1] : null;

        private Entity Find(string key, string word)
        {
            foreach (Entity entity in level.Entities)
            {
                if (entity.Number != WORLD && Is(WordOf(entity, key), word))
                {
                    return entity;
                }
            }

            return null;
        }

        private static string WordOf(Entity entity, string key) =>
            entity.Words != null && entity.Words.TryGetValue(key, out string word) && word != null
                ? word : string.Empty;

        private static bool Is(string word, string other) => word.Equals(other, StringComparison.OrdinalIgnoreCase);
    }
}
