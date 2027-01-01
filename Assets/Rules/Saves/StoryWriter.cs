using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes the blocks of a story, for a save with a level, and the save that has nothing but a story.
    /// </summary>
    internal sealed class StoryWriter
    {
        private readonly StoryParts parts;
        private readonly IDevices devices;

        /// <param name="parts">Write what the story has in records.</param>
        /// <param name="devices">Asked to complete the devices of a story before it is written.</param>
        public StoryWriter(StoryParts parts, IDevices devices)
        {
            this.parts = parts;
            this.devices = devices;
        }

        /// <summary>The save of a story alone.</summary>
        /// <param name="level">The one that the party stands in.</param>
        /// <param name="keepsGone">Whether what is gone from the levels stands behind all else.</param>
        /// <returns>The whole file.</returns>
        public byte[] Write(
            Story story, Level level, string comment, string line, DateTime written, bool keepsGone)
        {
            byte[][] blocks = BlocksOf(story, level, true).ToArray();
            IEnumerable<byte[]> gone = blocks.Where(block => keepsGone && new Block(block).Is(BlockKinds.GONE));
            return Packing.Pack(
                BlockOrder.Of(blocks.Where(block => BlockKinds.GoesAlone(new Block(block))), Array.Empty<byte[]>())
                    .Prepend(new StoryHeader(comment, line, story.Played, written).Write()).Concat(gone));
        }

        /// <summary>All blocks of a story as it is now, each with its head, in no order that counts.</summary>
        /// <param name="level">The one that the party stands in.</param>
        /// <param name="isAlone">Whether the save is to have the story without that level.</param>
        public IEnumerable<byte[]> BlocksOf(Story story, Level level, bool isAlone)
        {
            devices.AddInsides(story);

            // What has a record goes by that alone.
            return story.Unread.Where(block => !HasRecord(new Block(block)))
                .Concat(parts.Write(story, level, isAlone));
        }

        private bool HasRecord(in Block block) => parts.Has(block) || block.Is(BlockKinds.AMBIENT_SCENES);
    }
}
