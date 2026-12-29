using System;

namespace Overdue.Saves
{
    /// <summary>
    /// The numbers that a save of the older kind has in the place of the <see cref="Deeds"/>. Its entities are turned
    /// to the numbers of all other saves as it is read, and back as it is written, so that nobody else knows of them.
    /// </summary>
    internal static class OlderDeeds
    {
        // In an older save 0 is a deed like others, and who does nothing has this one.
        private const int NONE = -1;

        // What the older kind has for each of the deeds, by its number. It has none for some of them, and six of its
        // own that are none of these: the first program takes those for nothing too when it reads such a save, and
        // so they are written as nothing.
        private static readonly int[] OLDER =
        {
            NONE, 42, 40, 41, 8, NONE, NONE, 44, 3, 25, NONE, 64, 21, 66, NONE, NONE, 45, 4, NONE, 26, 57, 50,
            7, 54, 0, NONE, 53, 52, 11, 39, 38, 36, 37, 46, 61, 16, 28, 5, 27, 23, 19, 43, NONE, NONE,
            NONE, 1, 65, NONE, 24, 20, 2, 9, 55, 13, 12, 56, 14, 22, NONE, 48, 49, 6, 59, 58, 30, 31,
            32, 62, 18, 15, 29, 34, 17, NONE, 10, 60, 67, NONE, 74, 75, 72, 73, 68, 69, 70, NONE, 76, NONE,
        };

        // Where an entity has a deed.
        private static readonly int[] PLACES =
        {
            NewPlaces.DEED_WHEN_STOPPED, EntityPlaces.NEXT_DEED, NewPlaces.DEED_WHEN_TOUCHED,
            EntityPlaces.DEED_WHEN_USED, EntityPlaces.DEED_AT_END,
        };

        /// <summary>Whether a save is of the older kind, by its blocks.</summary>
        public static bool AreIn(SavedBlocks blocks) =>
            blocks.Find(BlockKinds.OLDER_DEEDS) != null && blocks.Find(BlockKinds.DEEDS) == null;

        /// <summary>Whether a level is written as a save of the older kind, by its blocks.</summary>
        public static bool AreIn(LevelBlocks blocks) =>
            blocks.Has(BlockKinds.OLDER_DEEDS) && !blocks.Has(BlockKinds.DEEDS);

        /// <summary>An entity of an older save with the numbers that all other saves have.</summary>
        public static SavedEntity Read(SavedEntity saved)
        {
            byte[] blocks = saved.Copy();
            Turn(blocks, older => older == NONE ? Deeds.NONE : Math.Max(Array.IndexOf(OLDER, older), Deeds.NONE));
            return SavedEntity.Of(blocks);
        }

        /// <summary>Turns the numbers of an entity back to those of an older save.</summary>
        /// <param name="blocks">What <see cref="SavedEntity.Copy"/> gives. Is changed.</param>
        public static void Write(byte[] blocks) =>
            Turn(blocks, deed => deed > Deeds.NONE && deed < OLDER.Length ? OLDER[deed] : NONE);

        private static void Turn(byte[] blocks, Func<int, int> turned)
        {
            Piece numbers = SavedEntity.Of(blocks).Numbers;
            var draft = new Draft(blocks, Block.HEAD_SIZE);
            foreach (int place in PLACES)
            {
                draft.Whole(place, turned(numbers.Whole(place)));
            }
        }
    }
}
