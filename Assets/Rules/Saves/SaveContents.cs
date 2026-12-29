using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>
    /// What is in a save: all that is needed is there and has its size, so that nothing can go wrong when the records
    /// are made from it. It never changes.
    /// </summary>
    internal sealed class SaveContents
    {
        /// <summary>The number of the entity that is the world.</summary>
        public const int WORLD = 0;

        /// <summary>
        /// That of the entity who led when the level was entered, and who leads when the save says it of nobody.
        /// </summary>
        public const int FIRST_OF_PARTY = 1;

        /// <summary>The size of the block with the time.</summary>
        public const int TIME_SIZE = 524;

        private readonly Piece time;
        private readonly Piece mapNumber;

        /// <param name="plain">An unpacked file.</param>
        /// <param name="parts">Read what the story has in records.</param>
        /// <exception cref="InvalidDataException">It is no save, or a broken one.</exception>
        public SaveContents(byte[] plain, StoryParts parts)
        {
            var reader = new PieceReader(new Piece(plain, 0, plain.Length));
            Header = SaveHeader.Read(reader);
            Blocks = new SavedBlocks(reader, parts);
            Texts = new SavedTexts(Need(BlockKinds.TEXTS, "map"));
            Corners = Blocks.Find(BlockKinds.CORNERS) is Piece corners ? new SavedCorners(corners) : SavedCorners.None;
            time = Need(BlockKinds.TIME, "time", TIME_SIZE);
            mapNumber = Need(BlockKinds.MAP_NUMBER, "number of the map", Piece.NUMBER_SIZE);
            Keys = SavedKeys.Read(Blocks.Find(BlockKinds.KEYS));
            Music = SavedMusic.Read(Blocks.Find(BlockKinds.MUSIC));
            Scenes = SavedScenes.Read(Blocks.WithRecord);
            Story = new SavedStory(parts, Blocks);
            Entities = InOrder(OlderDeeds.AreIn(Blocks) ? Blocks.Entities.Select(OlderDeeds.Read) : Blocks.Entities);
            Leader = FindLeader(Entities);
        }

        public SaveHeader Header { get; }

        public SavedBlocks Blocks { get; }

        public SavedTexts Texts { get; }

        /// <summary>
        /// Without any corner for a save that has no table of them, as some have that this program did not write.
        /// </summary>
        public SavedCorners Corners { get; }

        /// <summary>By their numbers. The first one is the world.</summary>
        public IReadOnlyList<SavedEntity> Entities { get; }

        /// <summary>The number of the entity whom the player leads. A level can be without.</summary>
        public int Leader { get; }

        /// <summary>The ticks since the level began.</summary>
        public int Ticks => time.Whole(0);

        /// <summary>What <see cref="Saves.MapNumber.Of"/> gives for the map that the save was made in.</summary>
        public int MapNumber => mapNumber.Whole(0);

        /// <summary>See <see cref="ISave.Keys"/>.</summary>
        public IReadOnlyList<IReadOnlyList<string>> Keys { get; }

        /// <summary>Null when none played.</summary>
        public string Music { get; }

        /// <summary>The scenes that play beside the game, the newest first.</summary>
        public IReadOnlyList<string> Scenes { get; }

        public SavedStory Story { get; }

        private static IReadOnlyList<SavedEntity> InOrder(IEnumerable<SavedEntity> entities)
        {
            SavedEntity[] sorted = entities.OrderBy(entity => entity.Number).ToArray();
            FormatGuard.Require(
                sorted.Length > 0 && sorted[0].Number == WORLD, "The save has no world, or an entity before it.");
            for (int index = 1; index < sorted.Length; index++)
            {
                FormatGuard.Require(sorted[index].Number != sorted[index - 1].Number, "Two entities have one number.");
            }

            return sorted;
        }

        // The first one of whom the save says it. The world is nobody.
        private static int FindLeader(IEnumerable<SavedEntity> entities)
        {
            foreach (SavedEntity entity in entities)
            {
                if (entity.Number != WORLD && entity.Numbers.Whole(EntityPlaces.LEADS) != 0)
                {
                    return entity.Number;
                }
            }

            return FIRST_OF_PARTY;
        }

        private Piece Need((uint, uint) kind, string what) =>
            Blocks.Find(kind) ?? throw new InvalidDataException($"The save has no {what}.");

        private Piece Need((uint, uint) kind, string what, int size)
        {
            Piece content = Need(kind, what);
            FormatGuard.Require(content.Length == size, $"In the save the {what} has not its size.");
            return content;
        }
    }
}
