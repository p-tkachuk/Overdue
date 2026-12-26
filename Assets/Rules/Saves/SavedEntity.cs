using System.Numerics;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>What a save says of an entity.</summary>
    internal readonly struct SavedEntity
    {
        // Its block with the head, and behind that the one about how it walks, if there is one.
        private readonly Piece whole;

        /// <exception cref="System.IO.InvalidDataException">It has not the size that all have.</exception>
        public SavedEntity(in Block block)
        {
            FormatGuard.Require(block.Content.Length == EntityPlaces.SIZE, "In the save an entity has not its size.");
            whole = block.Whole;
        }

        private SavedEntity(Piece whole)
        {
            this.whole = whole;
        }

        /// <summary>What <see cref="Copy"/> has given.</summary>
        /// <exception cref="System.IO.InvalidDataException">It is not that.</exception>
        public static SavedEntity Of(byte[] blocks)
        {
            var reader = new PieceReader(new Piece(blocks, 0, blocks.Length));
            var entity = new SavedEntity(reader.Block());
            return reader.IsAtEnd ? entity : entity.WithWalk(reader.Block());
        }

        public int Number => Numbers.Whole(EntityPlaces.NUMBER);

        /// <summary>All that its block has, by the <see cref="EntityPlaces"/>.</summary>
        public Piece Numbers => whole.Part(Block.HEAD_SIZE, EntityPlaces.SIZE);

        public string Class => Word(EntityPlaces.CLASS);

        public string Model => Word(EntityPlaces.MODEL);

        /// <summary>When it does by itself what comes next, as a tick; 0 for never.</summary>
        public long Next => SavedTime.TickOf(Numbers.Number(EntityPlaces.NEXT));

        /// <summary>
        /// How it walks; null when the save says nothing about that, as when there is a block for it which is not in
        /// use.
        /// </summary>
        public SavedWalk? Walk
        {
            get
            {
                Piece rest = whole.From(Block.HEAD_SIZE + EntityPlaces.SIZE);
                if (rest.Length < Block.HEAD_SIZE + WalkPlaces.SIZE)
                {
                    return null;
                }

                Piece row = rest.From(Block.HEAD_SIZE);
                return row.Whole(WalkPlaces.IS_USED) != 0 ? new SavedWalk(row) : (SavedWalk?)null;
            }
        }

        /// <param name="next">The block that stands right behind this one, about how it walks.</param>
        public SavedEntity WithWalk(in Block next) => new SavedEntity(whole.With(next.Whole));

        /// <summary>The text of a field, by the <see cref="EntityPlaces"/>; empty for none.</summary>
        public string Word(int at) => Numbers.Field(at, EntityPlaces.WORD_SIZE);

        public Vector3 Three(int at) => Numbers.Three(at);

        /// <summary>Whether any of some bits is set in one of its numbers.</summary>
        public bool Has(int at, int bits) => (Numbers.Whole(at) & bits) != 0;

        /// <summary>Its blocks as they stood in the file.</summary>
        public byte[] Copy() => whole.Copy();
    }
}
