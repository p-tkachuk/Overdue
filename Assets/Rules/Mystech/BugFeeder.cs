using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Looks after the petals, and feeds bugs with them.</summary>
    internal sealed class BugFeeder
    {
        private readonly IThings things;
        private readonly IDevices devices;
        private readonly NodeDraw nodes;

        public BugFeeder(IThings things, IDevices devices, NodeDraw nodes)
        {
            this.things = things;
            this.devices = devices;
            this.nodes = nodes;
        }

        public void AddPetal(Story story)
        {
            things.Give(story.Party, BugBox.PETAL);
            Count(story);
        }

        public Feeding Feed(Story story, BoxedBug bug)
        {
            if (bug.Bug.Size == Bug.NODES)
            {
                return Feeding.Full;
            }

            if (story.Bugs.Petals <= 0 || story.Party.Count(BugBox.PETAL) <= 0)
            {
                return Feeding.NoPetal;
            }

            Nodes node = nodes.DrawOne(
                one => (bug.Bug.Nodes & one) == 0 && !story.Bugs.Has(new Bug(bug.Bug.Kind, bug.Bug.Nodes | one)));
            if (node == Nodes.None)
            {
                return Feeding.LikeAnother;
            }

            devices.Free(story, bug);
            bug.Bug = new Bug(bug.Bug.Kind, bug.Bug.Nodes | node);
            story.Bugs.Sort(bug.Bug.Kind);
            things.Take(story.Party, BugBox.PETAL);
            Count(story);
            return Feeding.Fed;
        }

        private static void Count(Story story) => story.Bugs.Petals = story.Party.Count(BugBox.PETAL);
    }
}
