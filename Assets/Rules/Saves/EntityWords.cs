using System;
using System.Collections.Generic;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Makes the words of an entity from those of its thing in the map and those that the save has.</summary>
    internal static class EntityWords
    {
        // A pause of the map and that of the save are the same if they are not farther apart.
        private const double SAME_PAUSE = 0.001;

        /// <summary>For one that no map has: the words of the save alone.</summary>
        public static IReadOnlyDictionary<string, string> Of(in SavedEntity entity)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            LayOver(words, entity);
            Put(words, WordKeys.TARGET, entity.Word(EntityPlaces.TARGET));
            Put(words, WordKeys.MODEL, entity.Model);
            Put(words, WordKeys.CLASS, Classes.NameHere(entity.Class));
            return words;
        }

        /// <param name="thing">What the map writes about it.</param>
        public static IReadOnlyDictionary<string, string> Of(
            in SavedEntity entity, IReadOnlyDictionary<string, string> thing)
        {
            Dictionary<string, string> words = thing.Copy();
            LayOver(words, entity);

            // A train keeps where its way begins: the save has something else in this field.
            if (!Classes.Is(entity.Class, Classes.TRAIN))
            {
                bool hasLine = thing.ContainsKey(WordKeys.COMMAND) && !thing.ContainsKey(WordKeys.TARGET);
                Put(words, hasLine ? WordKeys.COMMAND : WordKeys.TARGET, entity.Word(EntityPlaces.TARGET));
            }

            double pause = LeadingNumber.Of(thing.Find(WordKeys.WAIT));
            if (IsAnotherPause(pause, entity))
            {
                words[WordKeys.WAIT] = Words.Write(entity.Numbers.Number(EntityPlaces.WAIT));
            }

            return words;
        }

        /// <summary>
        /// Whether a word for the pause says something, and something else than the save. A pause of 0 says nothing.
        /// </summary>
        public static bool IsAnotherPause(double pause, in SavedEntity entity) =>
            pause != 0 && Math.Abs(pause - entity.Numbers.Number(EntityPlaces.WAIT)) > SAME_PAUSE;

        private static void LayOver(IDictionary<string, string> words, in SavedEntity entity)
        {
            foreach ((int at, string key) in EntityPlaces.WORDS)
            {
                Put(words, key, entity.Word(at));
            }
        }

        // An empty field says that there is no such word.
        private static void Put(IDictionary<string, string> words, string key, string text)
        {
            if (text.Length > 0)
            {
                words[key] = text;
            }
            else
            {
                words.Remove(key);
            }
        }
    }
}
