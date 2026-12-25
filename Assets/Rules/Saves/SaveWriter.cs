using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes a save of the two records: the blocks of the one that they were read from, with what is another by now
    /// laid over them, and new ones for all who were made since.
    /// </summary>
    internal sealed class SaveWriter
    {
        private readonly EntitiesWriter entities;
        private readonly LevelWriter levels;

        public SaveWriter(EntitiesWriter entities, LevelWriter levels)
        {
            this.entities = entities;
            this.levels = levels;
        }

        /// <returns>The whole file.</returns>
        /// <exception cref="NotSupportedException">The level comes from no save.</exception>
        public byte[] Write(Story story, Level level, string comment)
        {
            if (level.Unread.Count == 0)
            {
                throw new NotSupportedException("A level that comes from no save cannot be saved yet.");
            }

            var blocks = new LevelBlocks(level.Unread);
            var texts = new SavedTexts(blocks.Find(BlockKinds.TEXTS).Value);
            IReadOnlyDictionary<int, byte[]> written = entities.Write(level, texts, blocks);
            levels.Write(level, texts, blocks, new HashSet<int>(written.Keys));
            return Packing.Pack(
                BlockOrder.Of(story.Unread.Concat(blocks.All), written.Values)
                    .Prepend(new SaveHeader(comment, story.Played).Write()));
        }
    }
}
