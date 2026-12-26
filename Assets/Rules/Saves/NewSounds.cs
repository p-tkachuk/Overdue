using System.Collections.Generic;
using System.Linq;

namespace Overdue.Saves
{
    /// <summary>Writes the sounds that new blocks name by their numbers.</summary>
    internal sealed class NewSounds
    {
        // A word can have so many names, for the beginning of a way, on it, and for its end.
        private const int NAMES_OF_WORD = 3;
        private const char BETWEEN_NAMES = ';';

        private readonly SoundNames sounds;

        public NewSounds(SoundNames sounds)
        {
            this.sounds = sounds;
        }

        /// <summary>The names in a word that can have several. What is behind the third one does not count.</summary>
        public static IReadOnlyList<string> NamesIn(string word) =>
            word.Split(BETWEEN_NAMES).Take(NAMES_OF_WORD).ToArray();

        /// <summary>The number of a sound; 0 for one without a name, or when the level has no room for it.</summary>
        public int NumberOf(string sound) => sounds.NumberOf(sound);

        /// <summary>Writes the sounds of a word one behind the other.</summary>
        /// <param name="at">The place of the first.</param>
        public void Write(NewBlock block, string key, int at)
        {
            IReadOnlyList<string> names = NamesIn(block.Text(key));
            for (int index = 0; index < names.Count; index++)
            {
                block.Numbers.Whole(at + index * Piece.NUMBER_SIZE, NumberOf(names[index]));
            }
        }
    }
}
