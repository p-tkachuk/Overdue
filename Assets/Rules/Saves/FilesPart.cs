using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The files of dialogs that are open: a block for each, with its name.</summary>
    internal sealed class FilesPart : IStoryPart
    {
        public (uint Module, uint Kind) Kind => BlockKinds.FILE_OF_DIALOGS;

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            string[] names = contents.Select(content => new PieceReader(content).LastEndedText()).ToArray();
            return story =>
            {
                foreach (string name in names)
                {
                    story.Open.Files.Add(name);
                }
            };
        }

        public IEnumerable<byte[]> Write(Story story, Level level) =>
            story.Open.Files.Select(name => new BlockBuilder().EndedText(name).ToArray());
    }
}
