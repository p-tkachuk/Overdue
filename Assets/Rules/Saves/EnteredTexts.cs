using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the first block of a level that comes from no save: the name of its map, how long it has run, its lamps,
    /// the names of its sounds, and what the world says of itself.
    /// </summary>
    internal static class EnteredTexts
    {
        private const int MILLISECONDS_OF_TICK = 100;

        // The clock of the first program begins so much later than the level.
        private const int CLOCK_BEHIND = 350;

        // The fields that the first program fills from the world as it loads a map, and never reads from a save: the
        // title, the world's own number for sounds, the sky, about what that turns and how fast, and the map's file.
        private const int TITLE = 0;
        private const int NUMBER_OF_WORLD = 1;
        private const int SKY = 2;
        private const int SKY_AXIS = 3;
        private const int SKY_SPEED = 4;
        private const int FILE = 8;
        private const string FILE_OF_MAP = "maps/{0}.bsp";
        private const string NUMBER = "F6";

        // Counted from behind the names: that the map is ready to be drawn, that a frame of it has come, and the
        // how manieth map this is since the first program began, for which any number does.
        private static readonly int[] ONES = { 0, 4, 1112 };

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

            draft.Whole(texts.BehindNames + LeaderWriter.NUMBER_IN_TEXTS, level.Leader?.Number ?? 0);
            draft.Whole(texts.Clock, Words.CutOff(Math.Max(level.Ticks * MILLISECONDS_OF_TICK - CLOCK_BEHIND, 0)));
            for (int number = 1; number <= Math.Min(sounds.Count, SavedTexts.LAST_SOUND); number++)
            {
                draft.Field(texts.PlaceOfSound(number), SavedTexts.FIELD_SIZE, sounds[number - 1]);
            }

            WriteLamps(level, texts, draft);
            WriteWorld(level, texts, draft);
            return block;
        }

        private static void WriteWorld(Level level, SavedTexts texts, Draft draft)
        {
            void Write(int field, string text) =>
                draft.Field(texts.PlaceOfField(field), SavedTexts.FIELD_SIZE, text);

            Write(FILE, string.Format(CultureInfo.InvariantCulture, FILE_OF_MAP, level.Map.Name));
            if (!(level.Find(SaveContents.WORLD)?.Words is IReadOnlyDictionary<string, string> world))
            {
                return;
            }

            Vector3 axis = world.Three(WordKeys.SKY_AXIS);
            Write(TITLE, world.Find(WordKeys.MESSAGE));
            Write(NUMBER_OF_WORLD, world.Whole(WordKeys.SOUNDS_OF_WAY).ToString(CultureInfo.InvariantCulture));
            Write(SKY, world.Find(WordKeys.SKY));
            Write(SKY_AXIS, string.Join(" ", Printed(axis.X), Printed(axis.Y), Printed(axis.Z)));
            Write(SKY_SPEED, Printed(world.Number(WordKeys.SKY_SPEED)));
        }

        private static string Printed(double number) => number.ToString(NUMBER, CultureInfo.InvariantCulture);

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
