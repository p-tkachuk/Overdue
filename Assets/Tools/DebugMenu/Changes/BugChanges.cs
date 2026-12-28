using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The bugs of the party's box.</summary>
    internal sealed class BugChanges
    {
        // The kinds that the game's own bench has a row for, and in its order.
        private static readonly int[] SHOWN = { 0, 1, 2, 3, 4, 5, 6, 7, Bug.WILD };

        private readonly PlayedStory play;

        public BugChanges(PlayedStory play) => this.play = play;

        /// <summary>How many kinds the menu shows.</summary>
        public static int RowCount => SHOWN.Length;

        /// <summary>The kind of a row, from 0 on.</summary>
        public static int KindAt(int row) => SHOWN[row];

        public string NameOf(int kind) => play.Bugs.Kinds[kind].Name;

        /// <summary>The bugs of a kind in the order of the box.</summary>
        public IList<BoxedBug> Of(int kind) => play.Story.Bugs.Of(kind);

        public bool HasRoomFor(int kind) => Of(kind).Count < BugBox.PLACES;

        /// <summary>The device that a bug sits in; null for a free one.</summary>
        public Thing HolderOf(BoxedBug bug) => play.Devices.HolderOf(play.Party, bug);

        /// <summary>Whether a bug is still in the box.</summary>
        public bool Has(BoxedBug bug) => bug != null && Of(bug.Bug.Kind).Contains(bug);

        /// <summary>The bug of the box that sits on a seat; null for none, and for one that is the device's own.</summary>
        public BoxedBug On(Thing thing, Seat seat) =>
            play.Devices.Look(thing).At(seat) is Bug there
                ? Of(there.Kind).FirstOrDefault(one => one.Bug.Equals(there) && HolderOf(one) == thing) : null;

        public string Add(int kind, Nodes nodes)
        {
            if (play.Bench.WhyFixed is string reason)
            {
                return reason;
            }

            return play.Bugs.Add(play.Story, new Bug(kind, nodes)) != null ? null
                : HasRoomFor(kind) ? "The box has a bug of this kind with the same nodes."
                : $"The box has no room for more than {BugBox.PLACES} of a kind.";
        }

        /// <summary>Gives a bug other nodes. It stays where it sits.</summary>
        public string SetNodes(BoxedBug bug, Nodes nodes) =>
            play.Bench.WhyFixed ?? (play.Bugs.Change(play.Story, bug, nodes)
                ? null : "The box has another bug of this kind with these nodes.");

        /// <summary>Takes a bug out of its device and out of the box, for good.</summary>
        public string Delete(BoxedBug bug)
        {
            if (play.Bench.WhyFixed is string reason)
            {
                return reason;
            }

            play.Bugs.Release(play.Story, bug);
            return null;
        }

        /// <summary>Fills all places of all kinds that the menu shows, with as many nodes as can be.</summary>
        public string Fill()
        {
            if (play.Bench.WhyFixed is string reason)
            {
                return reason;
            }

            Bug[] sizes = Enumerable.Range(0, (int)Nodes.All + 1).Select(nodes => new Bug(0, (Nodes)nodes))
                .Distinct().OrderByDescending(bug => bug.Count).ToArray();
            foreach (int kind in SHOWN)
            {
                foreach (Bug size in sizes.TakeWhile(_ => HasRoomFor(kind)))
                {
                    play.Bugs.Add(play.Story, new Bug(kind, size.Nodes));
                }
            }

            return null;
        }

        /// <summary>Takes away for good all bugs that are in no device.</summary>
        public string DeleteFree()
        {
            if (play.Bench.WhyFixed is string reason)
            {
                return reason;
            }

            foreach (int kind in SHOWN)
            {
                foreach (BoxedBug bug in Of(kind).Where(one => HolderOf(one) == null).ToArray())
                {
                    play.Bugs.Release(play.Story, bug);
                }
            }

            return null;
        }
    }
}
