using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The box of bugs. What stands in its block only the part MysTech knows.</summary>
    internal sealed class BugsPart : SinglePart
    {
        private readonly IBugs bugs;

        public BugsPart(IBugs bugs)
            : base(BlockKinds.BUGS)
        {
            this.bugs = bugs;
        }

        public override IEnumerable<byte[]> Write(Story story, Level level) => new[] { bugs.Write(story.Bugs) };

        protected override void Read(PieceReader reader, Story story) => bugs.Read(reader.Rest().Copy(), story.Bugs);
    }
}
