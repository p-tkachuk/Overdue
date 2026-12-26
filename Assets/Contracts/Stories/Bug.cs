using System;

namespace Overdue.Stories
{
    /// <summary>
    /// A bug, of which MysTech devices are put together: its kind and the nodes that it has. By these two it is known,
    /// and the party never has two that are alike in both.
    /// </summary>
    public readonly struct Bug : IEquatable<Bug>
    {
        public const int KINDS = 16;

        /// <summary>The kind that stands for all others. It counts as if it had every node.</summary>
        public const int WILD = 15;

        /// <summary>How many nodes there are.</summary>
        public const int NODES = 7;

        private readonly Nodes nodes;

        /// <param name="nodes">The white one is always among them, named or not.</param>
        public Bug(int kind, Nodes nodes)
        {
            Kind = kind;
            this.nodes = nodes;
        }

        /// <summary>From 0 on. What a kind is called and does, the part MysTech knows.</summary>
        public int Kind { get; }

        /// <summary>Those that it has itself, also when it is a wild one.</summary>
        public Nodes Nodes => nodes | Nodes.White;

        /// <summary>How many nodes it has itself, from 1 to 7.</summary>
        public int Count
        {
            get
            {
                int count = 0;
                for (int node = 0; node < NODES; node++)
                {
                    count += Has(node) ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>With how many nodes it counts, which the screens call its level: 7 for a wild one.</summary>
        public int Size => Kind == WILD ? NODES : Count;

        /// <param name="node">From 0 to 6, in the order of <see cref="Stories.Nodes"/>.</param>
        public bool Has(int node) => (Nodes & (Nodes)(1 << node)) != 0;

        /// <summary>Whether it counts as having a node: a wild one has them all.</summary>
        public bool Covers(int node) => Kind == WILD || Has(node);

        public bool Equals(Bug other) => Kind == other.Kind && Nodes == other.Nodes;

        public override bool Equals(object other) => other is Bug bug && Equals(bug);

        public override int GetHashCode() => (Kind << NODES) + (int)Nodes;

        public override string ToString() => $"kind {Kind} with {Nodes}";
    }

    /// <summary>
    /// The nodes of a hexagon. White, the one in the middle, has the number 0, and the others stand round it in this
    /// order, from red with 1 to purple with 6, which is red's neighbour.
    /// </summary>
    [Flags]
    public enum Nodes
    {
        None = 0,
        White = 1,
        Red = 2,
        Yellow = 4,
        Green = 8,
        Cyan = 16,
        Blue = 32,
        Purple = 64,
        All = 127,
    }
}
