using System;
using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>Writes the words of an entity into its new block, as far as that has places for them.</summary>
    internal static class NewWords
    {
        // One with a color of its own is lit by that alone.
        private const int IS_LIT_BY_COLOR = -1;

        // Where a sound begins to get lost is told by the fraction of a number, which must not come to a whole one.
        private const double LEAST_FRACTION = 0.01;
        private const double MOST_FRACTION = 0.99;

        public static void Write(NewBlock block)
        {
            Draft numbers = block.Numbers;
            foreach ((int at, string key) in EntityPlaces.WORDS)
            {
                numbers.Field(at, EntityPlaces.WORD_SIZE, block.Text(key));
            }

            (int surroundings, string word) = NewPlaces.SURROUNDINGS;
            numbers.Field(surroundings, EntityPlaces.WORD_SIZE, block.Text(word));

            // A train has something else in this field, and nothing when it is at rest.
            if (block.Class != Classes.TRAIN)
            {
                string target = block.Has(WordKeys.TARGET) ? WordKeys.TARGET : WordKeys.COMMAND;
                numbers.Field(EntityPlaces.TARGET, EntityPlaces.WORD_SIZE, block.Text(target));
            }

            foreach ((int at, string key, string other) in NewPlaces.WHOLE_WORDS)
            {
                numbers.Whole(at, block.Whole(Given(block, key, other)));
            }

            foreach ((int at, string key, string other) in NewPlaces.NUMBER_WORDS)
            {
                numbers.Number(at, (float)block.Number(Given(block, key, other)));
            }

            WriteHowSoundIsLost(block);
        }

        /// <summary>For one without a kind: how it looks. For all others that is written as it is now.</summary>
        public static void WriteLook(NewBlock block)
        {
            Draft numbers = block.Numbers;
            IReadOnlyDictionary<string, string> words = block.Entity.Words;
            if (block.Has(WordKeys.COLOR))
            {
                numbers.Whole(EntityPlaces.LIGHTING_NUMBER, IS_LIT_BY_COLOR);
                numbers.Three(EntityPlaces.LIGHTING_COLOR, words.Three(WordKeys.COLOR));
            }
            else
            {
                numbers.Whole(EntityPlaces.LIGHTING_NUMBER, block.Whole(WordKeys.LIGHTING));
                numbers.Number(EntityPlaces.LIGHTING_COLOR, (float)block.Number(WordKeys.RED));
                numbers.Number(EntityPlaces.LIGHTING_COLOR + Piece.NUMBER_SIZE, (float)block.Number(WordKeys.GREEN));
                numbers.Number(EntityPlaces.LIGHTING_COLOR + 2 * Piece.NUMBER_SIZE, (float)block.Number(WordKeys.BLUE));
            }

            numbers.Bits(EntityPlaces.LOOK_BITS, EntityBits.SCALES_WHOLE, block.Number(WordKeys.SCALES_WHOLE) != 0);
            if (block.Has(WordKeys.SCALE))
            {
                numbers.Three(EntityPlaces.SCALE, words.Three(WordKeys.SCALE));
            }

            numbers.Three(EntityPlaces.OFFSET, words.Three(WordKeys.OFFSET));
        }

        private static string Given(NewBlock block, string key, string other) =>
            other != null && !block.Has(key) ? other : key;

        // Two words for how far a sound is heard come before the one word for how soon it gets lost.
        private static void WriteHowSoundIsLost(NewBlock block)
        {
            double least = block.Number(WordKeys.LEAST);
            double most = block.Number(WordKeys.MOST);
            if (least != 0 && most != 0)
            {
                double both = Math.Truncate(most) + Math.Clamp(least / most, LEAST_FRACTION, MOST_FRACTION);
                block.Numbers.Number(
                    EntityPlaces.GETS_LOST, (float)(block.Number(WordKeys.IS_FLAT) != 0 ? -both : both));
            }
        }
    }
}
