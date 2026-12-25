using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Saves
{
    /// <summary>
    /// By what an entity of a save is told to be a certain thing of the map. Texts are numbers here, the same one for
    /// the same text in any case, as each entity is compared with each thing.
    /// </summary>
    internal readonly struct ThingMark
    {
        /// <summary>A <see cref="Sort"/> that nothing has.</summary>
        public const int NO_SORT = -1;

        // Between a class and a body: neither can have it in it.
        private const char BETWEEN = '\0';

        // How far something can have come from its place and still count as there: who stood in the air was put on the
        // ground.
        private const float ASIDE = 1.5f;
        private const float UP = 64f;

        private readonly int name;
        private readonly Vector3 place;

        private ThingMark(int sort, int name, Vector3 place)
        {
            Sort = sort;
            this.name = name;
            this.place = place;
        }

        /// <summary>The class, and the body for one that is a body of the map. Neither ever changes.</summary>
        public int Sort { get; }

        /// <summary>That of a thing of the map. One without a place is at 0 0 0.</summary>
        /// <param name="texts">Gets the texts that are not in it yet.</param>
        public static ThingMark Of(IReadOnlyDictionary<string, string> thing, IDictionary<string, int> texts) =>
            new ThingMark(
                NumberOf(SortOf(thing.Find(WordKeys.CLASS), thing.Find(WordKeys.MODEL)), texts),
                NumberOf(thing.Find(WordKeys.NAME), texts), Words.Three(thing.Find(WordKeys.PLACE)));

        /// <param name="texts">Gets the texts that are not in it yet.</param>
        public static ThingMark Of(in SavedEntity entity, IDictionary<string, int> texts) =>
            new ThingMark(
                NumberOf(SortOf(entity.Class, entity.Model), texts),
                NumberOf(entity.Word(EntityPlaces.NAME), texts), entity.Three(EntityPlaces.PLACE));

        /// <summary>How much speaks for the two being the same, if they are of one sort: 0, 1 or 2.</summary>
        public int LikenessTo(in ThingMark other)
        {
            Vector3 apart = Vector3.Abs(place - other.place);
            bool isThere = apart.X <= ASIDE && apart.Y <= ASIDE && apart.Z <= UP;
            return (name == other.name ? 1 : 0) + (isThere ? 1 : 0);
        }

        private static string SortOf(string name, string model) =>
            name + BETWEEN + (Words.IsBody(model) ? model : string.Empty);

        private static int NumberOf(string text, IDictionary<string, int> texts)
        {
            if (!texts.TryGetValue(text, out int number))
            {
                number = texts.Count;
                texts.Add(text, number);
            }

            return number;
        }
    }
}
