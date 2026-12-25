using System;
using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>
    /// The blocks of a level, but for those of its entities, as they are to be written. What is changed here is changed
    /// in copies, as a level goes on after it was saved.
    /// </summary>
    internal sealed class LevelBlocks
    {
        private readonly List<byte[]> blocks;

        // Those of them that were made here.
        private readonly HashSet<byte[]> copies = new HashSet<byte[]>();

        /// <param name="blocks">Each with its head. They are never changed.</param>
        public LevelBlocks(IEnumerable<byte[]> blocks)
        {
            this.blocks = new List<byte[]>(blocks);
        }

        /// <summary>Each with its head.</summary>
        public IReadOnlyList<byte[]> All => blocks;

        public bool Has((uint, uint) kind) => IndexOf(kind) >= 0;

        /// <summary>What is in the first block of a kind; null when there is none.</summary>
        public Piece? Find((uint, uint) kind)
        {
            int index = IndexOf(kind);
            return index < 0 ? (Piece?)null : new Block(blocks[index]).Content;
        }

        /// <summary>To write into the first block of a kind, which has to be there, behind its head.</summary>
        public Draft Change((uint, uint) kind)
        {
            int index = IndexOf(kind);
            if (index < 0)
            {
                throw new ArgumentException($"The level has no block {kind}.", nameof(kind));
            }

            if (!copies.Contains(blocks[index]))
            {
                blocks[index] = (byte[])blocks[index].Clone();
                copies.Add(blocks[index]);
            }

            return new Draft(blocks[index], Block.HEAD_SIZE);
        }

        /// <summary>Puts a block in the place of the first one of its kind, or behind all when there is none.</summary>
        /// <param name="block">With its head.</param>
        public void Put((uint, uint) kind, byte[] block)
        {
            int index = IndexOf(kind);
            if (index < 0)
            {
                blocks.Add(block);
            }
            else
            {
                blocks[index] = block;
            }
        }

        /// <summary>Takes the first block of a kind away, if there is one.</summary>
        public void Remove((uint, uint) kind)
        {
            int index = IndexOf(kind);
            if (index >= 0)
            {
                blocks.RemoveAt(index);
            }
        }

        private int IndexOf((uint, uint) kind) => blocks.FindIndex(block => new Block(block).Is(kind));
    }
}
