using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What a box can have, and in which order.</summary>
    internal static class BoxOrder
    {
        public static bool Has(this BugBox box, Bug bug) => box.Of(bug.Kind).Any(one => one.Bug.Equals(bug));

        public static bool HasRoomFor(this BugBox box, int kind) => box.Of(kind).Count < BugBox.PLACES;

        /// <summary>Puts a bug in the box that it does not have, in its place.</summary>
        public static BoxedBug Add(this BugBox box, Bug bug)
        {
            var boxed = new BoxedBug(bug);
            box.Of(bug.Kind).Add(boxed);
            box.Sort(bug.Kind);
            return boxed;
        }

        /// <summary>Puts the bugs of a kind in their order.</summary>
        public static void Sort(this BugBox box, int kind)
        {
            IList<BoxedBug> bugs = box.Of(kind);
            BoxedBug[] sorted = bugs.OrderByDescending(one => one.Bug.Count).ThenByDescending(one => one.Bug.Nodes)
                .ToArray();
            bugs.Clear();
            foreach (BoxedBug bug in sorted)
            {
                bugs.Add(bug);
            }
        }
    }
}
