using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The save of a level and its story that has been read and checked. The records are made from it anew each time.
    /// </summary>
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

        public string Line => null;

        public DateTime? Written => null;

        public string Comment => contents.Header.Comment;

        public long Played => contents.Header.Played;

        public IReadOnlyList<IReadOnlyList<string>> Keys => contents.Keys;

        public Story Story() => contents.Story.Make(contents.Header.Played);

        public Level Level(IMap map) => levels.Make(contents, map);
    }
}
