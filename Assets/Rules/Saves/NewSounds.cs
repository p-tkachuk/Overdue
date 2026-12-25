using System;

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

        /// <summary>The number of a sound; 0 for one without a name, or when the level has no room for it.</summary>
        public int NumberOf(string sound) => sounds.NumberOf(sound);

        /// <summary>Writes the sounds of a word one behind the other.</summary>
        /// <param name="at">The place of the first.</param>
        public void Write(NewBlock block, string key, int at)
        {
            string[] names = block.Text(key).Split(BETWEEN_NAMES);
            for (int index = 0; index < Math.Min(names.Length, NAMES_OF_WORD); index++)
            {
                block.Numbers.Whole(at + index * Piece.NUMBER_SIZE, NumberOf(names[index]));
            }
        }
    }
}
