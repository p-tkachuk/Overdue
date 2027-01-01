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
        private readonly StoryWriter stories;

        /// <param name="entered">Asked about a level that comes from no save.</param>
        /// <param name="stories">Asked for the blocks of the story.</param>
        public SaveWriter(EnteredLevel entered, EntitiesWriter entities, LevelWriter levels, StoryWriter stories)
        {
            this.entered = entered;
            this.entities = entities;
            this.levels = levels;
            this.stories = stories;
        }

        /// <returns>The whole file.</returns>
        public byte[] Write(Story story, Level level, string comment)
        {
            IEnumerable<byte[]> ofStory = stories.BlocksOf(story, level, false);
            EnteredCamera camera = level.Unread.Count == 0 ? new EnteredCamera(level) : null;
            var blocks = new LevelBlocks(camera == null ? level.Unread : entered.Make(level, camera));
            var texts = new SavedTexts(blocks.Find(BlockKinds.TEXTS).Value);
            IReadOnlyDictionary<int, byte[]> written = entities.Write(
                level, story.Party, texts, blocks, camera);
            levels.Write(level, texts, blocks, new HashSet<int>(written.Keys));
            return Packing.Pack(
                BlockOrder.Of(ofStory.Concat(blocks.All), written.Values)
                    .Prepend(new SaveHeader(comment, story.Played).Write()));
        }
    }
}
