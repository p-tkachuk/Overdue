using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Settings;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes what the blocks of a level say of it as a whole: its time, its lamps, its music, the scenes beside the
    /// game, the keys, and what streams out of its entities.
    /// </summary>
    internal sealed class LevelWriter
    {
        // In the block with the time.
        private const int TICKS = 0;
        private const int SECONDS = 4;

        private const int MILLISECONDS_OF_TICK = 100;

        private readonly IKeys keys;

        public LevelWriter(IKeys keys)
        {
            this.keys = keys;
        }

        /// <param name="texts">What the first of the blocks said before anything was written.</param>
        /// <param name="inFile">The numbers of the entities that are written.</param>
        public void Write(Level level, SavedTexts texts, LevelBlocks blocks, ISet<int> inFile)
        {
            WriteEnd(inFile.Max(), blocks);
            WriteTime(level, texts, blocks);
            WriteLamps(level, texts, blocks);
            WriteMusic(level, blocks);
            SavedView.Write(level, blocks);
            blocks.Put(BlockKinds.AMBIENT_SCENES, SavedScenes.Write(level.AmbientScenes));
            if (blocks.Has(BlockKinds.KEYS))
            {
                blocks.Put(BlockKinds.KEYS, SavedKeys.Write(keys));
            }

            if (SavedPlumes.Write(level, blocks.Find(BlockKinds.PLUMES), inFile) is byte[] plumes)
            {
                blocks.Put(BlockKinds.PLUMES, plumes);
            }
        }

        /// <summary>Writes how long a level has run into the block with the time.</summary>
        public static void WriteTicks(Level level, Draft time)
        {
            time.Whole(TICKS, unchecked((int)level.Ticks));
            time.Number(SECONDS, SavedTime.Of(level.Ticks));
        }

        // Whom the first program does not look at is not there for it.
        private static void WriteEnd(int highest, LevelBlocks blocks)
        {
            if (blocks.Find(BlockKinds.END_OF_ENTITIES) is Piece end && end.Length >= Piece.NUMBER_SIZE
                && highest >= end.Whole(0))
            {
                blocks.Change(BlockKinds.END_OF_ENTITIES).Whole(0, highest + 1);
            }
        }

        private static void WriteTime(Level level, SavedTexts texts, LevelBlocks blocks)
        {
            if (!(blocks.Find(BlockKinds.TIME) is Piece time) || time.Whole(TICKS) == level.Ticks)
            {
                return;
            }

            long gone = level.Ticks - time.Whole(TICKS);
            int clock = blocks.Find(BlockKinds.TEXTS).Value.Whole(texts.Clock);
            blocks.Change(BlockKinds.TEXTS).Whole(texts.Clock, unchecked((int)(clock + gone * MILLISECONDS_OF_TICK)));
            WriteTicks(level, blocks.Change(BlockKinds.TIME));
        }

        // One that flickers is not out, and goes on as it did.
        private static void WriteLamps(Level level, SavedTexts texts, LevelBlocks blocks)
        {
            foreach (Entity entity in level.Entities)
            {
                int lamp = Classes.Of(entity) == Classes.LAMP ? Words.Whole(entity.Words.Find(WordKeys.STYLE)) : 0;
                bool isOut = level.Lights.Out.Contains(lamp);
                if (lamp >= Lights.FIRST_SWITCHED && SavedTexts.HasLamp(lamp) && isOut != texts.IsOut(lamp))
                {
                    blocks.Change(BlockKinds.TEXTS).Field(
                        texts.PlaceOfLamp(lamp), SavedTexts.FIELD_SIZE, isOut ? SavedTexts.DARK : SavedTexts.LIT);
                }
            }
        }

        private static void WriteMusic(Level level, LevelBlocks blocks)
        {
            if (level.Music == SavedMusic.Read(blocks.Find(BlockKinds.MUSIC)))
            {
                return;
            }

            if (level.Music == null)
            {
                blocks.Remove(BlockKinds.MUSIC);
            }
            else
            {
                blocks.Put(BlockKinds.MUSIC, SavedMusic.Write(level.Music));
            }
        }
    }
}
