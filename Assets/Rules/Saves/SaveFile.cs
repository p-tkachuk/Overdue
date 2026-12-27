using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>A save that has been read and checked. The records are made from it anew each time.</summary>
    internal sealed class SaveFile : ISave
    {
        private readonly SaveContents contents;
        private readonly LevelMaker levels;

        public SaveFile(SaveContents contents, LevelMaker levels)
        {
            this.contents = contents;
            this.levels = levels;
        }

        public string MapName => contents.Texts.MapName;

        public string Comment => contents.Header.Comment;

        public long Played => contents.Header.Played;

        public IReadOnlyList<IReadOnlyList<string>> Keys => contents.Keys;

        public Story Story()
        {
            var story = new Story { Played = contents.Header.Played };
            foreach (Piece block in contents.Blocks.OfStory)
            {
                story.Unread.Add(block.Copy());
            }

            contents.Story.PutInto(story);
            return story;
        }

        public Level Level(IMap map) => levels.Make(contents, map);
    }
}
