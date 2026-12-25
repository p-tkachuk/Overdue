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

        // That of the entity who leads when the save says it of nobody.
        private const int FIRST_OF_PARTY = 1;

        private const int TIME_SIZE = 524;

        // What every save begins with.
        private static readonly int[] MARKS = { 1004, 988, 432, 38543406 };

        private readonly Piece time;
        private readonly Piece mapNumber;

        /// <param name="plain">An unpacked file.</param>
        /// <exception cref="InvalidDataException">It is no save, or a broken one.</exception>
        public SaveContents(byte[] plain)
        {
            var reader = new PieceReader(new Piece(plain, 0, plain.Length));
            foreach (int mark in MARKS)
            {
                FormatGuard.Require(reader.Whole() == mark, "The file does not begin as a save does.");
            }

            // The length of the texts, which they have themselves too.
            reader.Whole();
            Comment = reader.Text();

            // The name of a player, which is the same in every save, and a text that is always empty.
            reader.Text();
            Played = reader.Whole();
            reader.Text();

            Blocks = new SavedBlocks(reader);
            Lamps = new SavedLamps(Need(BlockKinds.LAMPS, "map"));
            Corners = new SavedCorners(Need(BlockKinds.CORNERS, "table of corners"));
            time = Need(BlockKinds.TIME, "time", TIME_SIZE);
            mapNumber = Need(BlockKinds.MAP_NUMBER, "number of the map", Piece.NUMBER_SIZE);
            Music = Blocks.Find(BlockKinds.MUSIC) is Piece music ? new PieceReader(music).Text() : null;
            Entities = InOrder(Blocks.Entities);
            Leader = FindLeader(Entities);
        }

        public string Comment { get; }

        /// <summary>In milliseconds.</summary>
        public int Played { get; }

        public SavedBlocks Blocks { get; }

        public SavedLamps Lamps { get; }

        public SavedCorners Corners { get; }

        /// <summary>By their numbers. The first one is the world.</summary>
        public IReadOnlyList<SavedEntity> Entities { get; }

        /// <summary>The number of the entity whom the player leads. A level can be without.</summary>
        public int Leader { get; }

        /// <summary>The ticks since the level began.</summary>
        public int Ticks => time.Whole(0);

        /// <summary>What <see cref="Saves.MapNumber.Of"/> gives for the map that the save was made in.</summary>
        public int MapNumber => mapNumber.Whole(0);

        /// <summary>Null when none played.</summary>
        public string Music { get; }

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
