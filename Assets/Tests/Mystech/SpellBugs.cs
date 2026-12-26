using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Made-up kinds of bugs. A bug puts out 4 for each node that it counts with, times what the node makes of it: 0 on
    /// the node with the number of its kind, 0.5 on the next one, then 1, 1.5, and from 0 on again. A wild one puts out
    /// 56 on every node.
    /// </summary>
    internal sealed class SpellBugs : IBugs
    {
        private const int EACH = 4;
        private const float STEP = 0.5f;

        private static readonly string[] CODES =
            "itch doze drip sink rasp blur pale glue a b c d e f g any".Split(' ');

        /// <param name="exist">Whether the copy has the tables of the bugs.</param>
        public SpellBugs(bool exist = true) => Kinds = exist
            ? CODES.Select((code, kind) => new BugKind("Bug" + kind, code, null, EACH)).ToArray()
            : Array.Empty<BugKind>();

        public IReadOnlyList<BugKind> Kinds { get; }

        public float Multiplier(Bug bug, int node) =>
            Kinds.Count == 0 ? 0f : bug.Kind == Bug.WILD ? 2f : (node - bug.Kind + 8) % 4 * STEP;

        public int Output(Bug bug, int node) => (int)(bug.Size * Multiplier(bug, node) * EACH);

        public int? KindOf(string name) => throw new NotSupportedException();

        public IReadOnlyList<BugLine> Lines(Bug bug) => throw new NotSupportedException();

        public bool Catch(Story story, int kind, int count, float spread) => throw new NotSupportedException();

        public void AddPetal(Story story) => throw new NotSupportedException();

        public Feeding Feed(Story story, BoxedBug bug) => throw new NotSupportedException();

        public void Release(Story story, BoxedBug bug) => throw new NotSupportedException();

        public BoxedBug Add(Story story, Bug bug) => throw new NotSupportedException();

        public bool Change(Story story, BoxedBug bug, Nodes nodes) => throw new NotSupportedException();

        public void Read(byte[] block, BugBox box) => throw new NotSupportedException();

        public byte[] Write(BugBox box) => throw new NotSupportedException();
    }
}
