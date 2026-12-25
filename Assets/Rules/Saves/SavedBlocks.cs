using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>
    /// The blocks of a save by whose they are. Each goes to one owner, in the order of the file, so that together they
    /// are all of the file but its header.
    /// </summary>
    internal sealed class SavedBlocks
    {
        private readonly List<SavedEntity> entities = new List<SavedEntity>();
        private readonly List<Piece> ofLevel = new List<Piece>();
        private readonly List<Piece> ofStory = new List<Piece>();

        /// <param name="reader">Stands behind the header.</param>
        /// <exception cref="System.IO.InvalidDataException">
        /// A block goes beyond the end, or an entity has another size than all have.
        /// </exception>
        public SavedBlocks(PieceReader reader)
        {
            bool isBehindEntity = false;
            while (!reader.IsAtEnd)
            {
                Block block = reader.Block();
                bool isEntity = block.Is(BlockKinds.ENTITY);
                if (isEntity)
                {
                    entities.Add(new SavedEntity(block));
                }
                else if (isBehindEntity && block.Is(BlockKinds.WALK))
                {
                    entities[^1] = entities[^1].WithWalk(block);
                }
                else
                {
                    (BlockKinds.IsOfLevel(block) ? ofLevel : ofStory).Add(block.Whole);
                }

                isBehindEntity = isEntity;
            }
        }

        public IReadOnlyList<SavedEntity> Entities => entities;

        /// <summary>Those of the level that belong to no entity.</summary>
        public IReadOnlyList<Piece> OfLevel => ofLevel;

        public IReadOnlyList<Piece> OfStory => ofStory;

        /// <summary>What is in the first block of a kind that is the level's; null when there is none.</summary>
        public Piece? Find((uint, uint) kind)
        {
            foreach (Piece whole in ofLevel)
            {
                var block = new Block(whole);
                if (block.Is(kind))
                {
                    return block.Content;
                }
            }

            return null;
        }
    }
}
