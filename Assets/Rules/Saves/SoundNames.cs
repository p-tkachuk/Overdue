using System;
using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>
    /// The names of the sounds that a level knows, by whose numbers its entities are heard. New ones can be added.
    /// </summary>
    internal sealed class SoundNames
    {
        private const char SEPARATOR = '/';
        private const char SEPARATOR_OF_MAPS = '\\';

        private readonly LevelBlocks blocks;
        private readonly SavedTexts texts;

        // What each name has for a number, letter by letter and in any case, and the numbers that have no name yet.
        private readonly Dictionary<string, int> numbers = new Dictionary<string, int>();
        private readonly Dictionary<string, int> numbersInAnyCase =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly Queue<int> free = new Queue<int>();

        /// <param name="blocks">Gets the new names.</param>
        /// <param name="texts">What they say of the sounds so far.</param>
        public SoundNames(LevelBlocks blocks, SavedTexts texts)
        {
            this.blocks = blocks;
            this.texts = texts;
            for (int number = 1; number <= SavedTexts.LAST_SOUND; number++)
            {
                string name = texts.TextAt(texts.PlaceOfSound(number));
                if (name.Length > 0)
                {
                    // Of several with one name the first one counts.
                    numbers.TryAdd(name, number);
                    numbersInAnyCase.TryAdd(name, number);
                }
                else
                {
                    free.Enqueue(number);
                }
            }
        }

        /// <summary>
        /// The number of a sound, which gets one if it has none; 0 when all are given away, and for one without a name.
        /// </summary>
        /// <param name="sound">As a map writes it.</param>
        public int NumberOf(string sound)
        {
            if (sound.Length == 0)
            {
                return 0;
            }

            string name = sound.Replace(SEPARATOR_OF_MAPS, SEPARATOR);
            if (numbers.TryGetValue(name, out int number) || numbersInAnyCase.TryGetValue(name, out number))
            {
                return number;
            }

            if (free.Count == 0)
            {
                return 0;
            }

            number = free.Dequeue();
            numbers.Add(name, number);
            numbersInAnyCase.Add(name, number);
            blocks.Change(BlockKinds.TEXTS).Field(texts.PlaceOfSound(number), SavedTexts.FIELD_SIZE, name);
            return number;
        }
    }
}
