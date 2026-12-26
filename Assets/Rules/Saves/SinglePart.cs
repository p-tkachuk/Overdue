using System;
using System.Collections.Generic;
using System.IO;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// A kind of which a save has one block, whose length depends on what is in it. Whether it is as it should be shows
    /// only when it is read.
    /// </summary>
    internal abstract class SinglePart : IStoryPart
    {
        protected SinglePart((uint, uint) kind)
        {
            Kind = kind;
        }

        public (uint Module, uint Kind) Kind { get; }

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            // Into a story that nobody gets. What can be read once can be read always.
            foreach (Piece content in contents)
            {
                Read(new PieceReader(content), new Story());
            }

            return story => Read(new PieceReader(contents[0]), story);
        }

        public abstract IEnumerable<byte[]> Write(Story story, Level level);

        /// <param name="reader">Stands at the beginning of the block.</param>
        /// <param name="story">A new one.</param>
        /// <exception cref="InvalidDataException">The block is not as it should be.</exception>
        protected abstract void Read(PieceReader reader, Story story);
    }
}
