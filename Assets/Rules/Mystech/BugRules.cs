using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Answers what is asked about bugs, and changes the box.</summary>
    internal sealed class BugRules : IBugs
    {
        private readonly BugFacts facts;
        private readonly DeviceRules devices;
        private readonly BugCatcher catcher;
        private readonly BugFeeder feeder;
        private readonly SavedBox saved;

        public BugRules(BugFacts facts, DeviceRules devices, IThings things, Dice dice)
        {
            this.facts = facts;
            this.devices = devices;
            var nodes = new NodeDraw(dice);
            catcher = new BugCatcher(nodes, dice);
            feeder = new BugFeeder(things, devices, nodes);
            saved = new SavedBox(facts);
        }

        public IReadOnlyList<BugKind> Kinds => facts.Kinds;

        public int? KindOf(string name) => facts.KindOf(name);

        public float Multiplier(Bug bug, int node) => facts.Multiplier(bug, node);

        public int Output(Bug bug, int node) => facts.Output(bug, node);

        public IReadOnlyList<BugLine> Lines(Bug bug) => facts.Lines(bug);

        public bool Catch(Story story, int kind, int count, float spread) =>
            facts.Exist && BugFacts.IsKind(kind) && catcher.Catch(story.Bugs, kind, count, spread);

        public void AddPetal(Story story) => feeder.AddPetal(story);

        public Feeding Feed(Story story, BoxedBug bug) => facts.Exist ? feeder.Feed(story, bug) : Feeding.NoPetal;

        public void Release(Story story, BoxedBug bug)
        {
            if (facts.Exist)
            {
                devices.Free(story, bug);
                story.Bugs.Of(bug.Bug.Kind).Remove(bug);
            }
        }

        public BoxedBug Add(Story story, Bug bug) =>
            facts.Exist && BugFacts.IsKind(bug.Kind) && story.Bugs.HasRoomFor(bug.Kind) && !story.Bugs.Has(bug)
                ? story.Bugs.Add(bug) : null;

        public bool Change(Story story, BoxedBug bug, Nodes nodes)
        {
            var changed = new Bug(bug.Bug.Kind, nodes);
            if (changed.Equals(bug.Bug))
            {
                return true;
            }

            if (!facts.Exist || story.Bugs.Has(changed))
            {
                return false;
            }

            devices.Change(story, bug, changed);
            story.Bugs.Sort(changed.Kind);
            return true;
        }

        public void Read(byte[] block, BugBox box) => saved.Read(block, box);

        public byte[] Write(BugBox box) => saved.Write(box);
    }
}
