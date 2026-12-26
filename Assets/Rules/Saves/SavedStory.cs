using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The blocks of a story that have a record, read and checked. It never changes.</summary>
    internal sealed class SavedStory
    {
        private readonly List<((uint, uint) Kind, Action<Story> Put)> found =
            new List<((uint, uint), Action<Story>)>();

        /// <param name="parts">Read them.</param>
        /// <param name="blocks">Those of a save. Others that are among them do not count here.</param>
        /// <exception cref="InvalidDataException">One of them is not as it should be.</exception>
        public SavedStory(StoryParts parts, IReadOnlyList<Block> blocks)
        {
            foreach (IStoryPart part in parts.All)
            {
                Piece[] contents = blocks.Where(block => block.Is(part.Kind)).Select(block => block.Content).ToArray();
                if (contents.Length > 0)
                {
                    found.Add((part.Kind, part.Read(contents)));
                }
            }

            FormatGuard.Require(
                !PairCountPart.IsAnyIn(blocks) || blocks.Any(block => block.Is(BlockKinds.NAMES_OF_PAIRS)),
                "The save counts pairs of classes and does not name them.");
        }

        /// <summary>Puts all that the blocks say into the records of a new story.</summary>
        public void PutInto(Story story)
        {
            foreach (((uint, uint) _, Action<Story> put) in found)
            {
                put(story);
            }
        }

        /// <summary>The party alone, for a level that is made without its story. It is new each time.</summary>
        public Party MakeParty()
        {
            var story = new Story();
            foreach (((uint, uint) kind, Action<Story> put) in found)
            {
                if (kind == BlockKinds.MEMBERS)
                {
                    put(story);
                }
            }

            return story.Party;
        }
    }
}
