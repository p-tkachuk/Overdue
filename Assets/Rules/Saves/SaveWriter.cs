using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// Makes a save of the two records: the blocks of the one that they were read from, with what is another by now
    /// laid over them, and new ones for all who were made since. For a level that comes from no save all are new.
    /// </summary>
    internal sealed class SaveWriter
    {
        private readonly EnteredLevel entered;
        private readonly EntitiesWriter entities;
        private readonly LevelWriter levels;

        /// <param name="entered">Asked about a level that comes from no save.</param>
        public SaveWriter(EnteredLevel entered, EntitiesWriter entities, LevelWriter levels)
        {
            this.entered = entered;
            this.entities = entities;
            this.levels = levels;
        }

        /// <returns>The whole file.</returns>
        public byte[] Write(Story story, Level level, string comment)
        {
            EnteredCamera camera = level.Unread.Count == 0 ? new EnteredCamera(level) : null;
            var blocks = new LevelBlocks(camera == null ? level.Unread : entered.Make(story.Unread, level, camera));
            var texts = new SavedTexts(blocks.Find(BlockKinds.TEXTS).Value);
            IReadOnlyDictionary<int, byte[]> written = entities.Write(level, texts, blocks, camera);
            levels.Write(level, texts, blocks, new HashSet<int>(written.Keys));

            // What has a record goes by that alone.
            IEnumerable<byte[]> ofStory = story.Unread
                .Where(block => !SavedBlocks.HasRecord(new Block(block))).Concat(SavedStory.Write(story));
            return Packing.Pack(
                BlockOrder.Of(ofStory.Concat(blocks.All), written.Values)
                    .Prepend(new SaveHeader(comment, story.Played).Write()));
        }
    }
}
