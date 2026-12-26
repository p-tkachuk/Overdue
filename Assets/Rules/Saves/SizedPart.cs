using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>A kind of which a save has one block, and this always of the same size.</summary>
    internal abstract class SizedPart : IStoryPart
    {
        private readonly int size;

        protected SizedPart((uint, uint) kind, int size)
        {
            Kind = kind;
            this.size = size;
        }

        public (uint Module, uint Kind) Kind { get; }

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            foreach (Piece content in contents)
            {
                FormatGuard.Require(content.Length == size, $"The block {Kind} of the save has not its size.");
            }

            return story => Read(contents[0], story);
        }

        public IEnumerable<byte[]> Write(Story story, Level level)
        {
            var content = new byte[size];
            Write(story, new Draft(content, 0));
            return new[] { content };
        }

        /// <param name="content">Has its size.</param>
        protected abstract void Read(Piece content, Story story);

        /// <param name="content">Has its size too, and all in it is 0.</param>
        protected abstract void Write(Story story, Draft content);
    }
}
