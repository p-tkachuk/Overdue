using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the first block of a level that comes from no save: the name of its map, how long it has run, its lamps and
    /// the names of its sounds.
    /// </summary>
    internal static class EnteredTexts
    {
        private const int MILLISECONDS_OF_TICK = 100;

        // The clock of the first program begins so much later than the level.
        private const int CLOCK_BEHIND = 350;

        // Where a 1 stands in every save, and where the number of the leader does, counted from behind the names.
        private static readonly int[] ONES = { 0, 4, 1112, 281948 };
        private const int LEADER = 281952;

        /// <param name="sounds">The names in the order of their numbers, from 1 on.</param>
        /// <returns>The block with its head.</returns>
        public static byte[] Make(Level level, IReadOnlyList<string> sounds)
        {
            string map = level.Map.Name;
            byte[] block = new BlockBuilder().Text(map).Text(map).Bytes(new byte[SavedTexts.SIZE_BEHIND_NAMES])
                .ToBlock(BlockKinds.TEXTS);
            var texts = new SavedTexts(new Block(block).Content);
            var draft = new Draft(block, Block.HEAD_SIZE);
            foreach (int one in ONES)
            {
                draft.Whole(texts.BehindNames + one, 1);
            }

            draft.Whole(texts.BehindNames + LEADER, level.Leader?.Number ?? 0);
            draft.Whole(texts.Clock, Words.CutOff(Math.Max(level.Ticks * MILLISECONDS_OF_TICK - CLOCK_BEHIND, 0)));
            for (int number = 1; number <= Math.Min(sounds.Count, SavedTexts.LAST_SOUND); number++)
            {
                draft.Field(texts.PlaceOfSound(number), SavedTexts.FIELD_SIZE, sounds[number - 1]);
            }

            WriteLamps(level, texts, draft);
            return block;
        }

        private static void WriteLamps(Level level, SavedTexts texts, Draft draft)
        {
            foreach (Entity entity in level.Entities)
            {
                int lamp = Classes.Of(entity) == Classes.LAMP ? entity.Words.Whole(WordKeys.STYLE) : 0;
                if (lamp >= Lights.FIRST_SWITCHED && SavedTexts.HasLamp(lamp))
                {
                    draft.Field(
                        texts.PlaceOfLamp(lamp), SavedTexts.FIELD_SIZE,
                        level.Lights.Out.Contains(lamp) ? SavedTexts.DARK : SavedTexts.LIT);
                }
            }
        }
    }
}
