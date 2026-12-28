using System.Collections.Generic;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>Puts the lines of a bug in the order of their numbers, in which they are painted.</summary>
    internal sealed class LineOrder
    {
        private readonly IBugs bugs;

        // The same list for all bugs, as this is asked for each of them in each frame.
        private readonly List<BugLine> ordered = new List<BugLine>();

        public LineOrder(IBugs bugs)
        {
            this.bugs = bugs;
        }

        /// <summary>The lines of a bug. They are only there until this is asked again.</summary>
        public List<BugLine> Of(Bug bug)
        {
            ordered.Clear();
            IReadOnlyList<BugLine> lines = bugs.Lines(bug);
            for (int index = 0; index < lines.Count; index++)
            {
                int place = ordered.Count;
                while (place > 0 && ordered[place - 1].Number > lines[index].Number)
                {
                    place--;
                }

                ordered.Insert(place, lines[index]);
            }

            return ordered;
        }
    }
}
