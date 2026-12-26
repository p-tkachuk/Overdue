using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The texts of the dialogs: a block for each, with its name and what it says.</summary>
    internal sealed class TextsPart : IStoryPart
    {
        public (uint Module, uint Kind) Kind => BlockKinds.TEXT_OF_DIALOGS;

        public Action<Story> Read(IReadOnlyList<Piece> contents)
        {
            (string Name, string Text)[] texts = contents.Select(Read).ToArray();
            return story =>
            {
                foreach ((string name, string text) in texts)
                {
                    story.Variables.Set(name, text);
                }
            };
        }

        public IEnumerable<byte[]> Write(Story story, Level level) => story.Variables.Texts.Select(
            one => new BlockBuilder().Bytes(SavedName.Write(one.Key)).EndedText(one.Value).ToArray());

        private static (string, string) Read(Piece content)
        {
            var reader = new PieceReader(content);
            string name = reader.Take(SavedName.SIZE).EndedText();
            return (name, reader.LastEndedText());
        }
    }
}
