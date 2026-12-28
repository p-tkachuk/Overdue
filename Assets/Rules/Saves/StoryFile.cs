using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The save of a story alone that has been read and checked. The story is made from it anew each time.
    /// </summary>
    internal sealed class StoryFile : ISave
    {
        private readonly StoryHeader header;
        private readonly SavedStory story;

        /// <param name="plain">An unpacked file for which <see cref="StoryHeader.IsIn"/> is true.</param>
        /// <param name="parts">Read what the story has in records.</param>
        /// <exception cref="System.IO.InvalidDataException">It is broken.</exception>
        public StoryFile(byte[] plain, StoryParts parts)
        {
            var reader = new PieceReader(new Piece(plain, 0, plain.Length));
            header = StoryHeader.Read(reader);
            story = new SavedStory(parts, new SavedBlocks(reader, parts));
        }

        public string MapName => null;

        public string Line => header.Line;

        public DateTime? Written => header.Written;

        public string Comment => header.Comment;

        public long Played => header.Played;

        public IReadOnlyList<IReadOnlyList<string>> Keys => Array.Empty<IReadOnlyList<string>>();

        public Story Story() => story.Make(header.Played);

        public Level Level(IMap map) => throw new InvalidOperationException("The save has a story alone and no level.");
    }
}
