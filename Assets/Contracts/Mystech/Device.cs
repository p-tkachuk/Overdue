using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// What is inside a MysTech device: a seat for a bug on each of its seven nodes, and four rows of three slots. A
    /// row is one thing that the device can do: the bugs in its slots say what, and those on the nodes that they cover
    /// say how strong it is and what it costs. Nobody changes it.
    /// </summary>
    public sealed class Device
    {
        public const int ROWS = 4;

        /// <summary>How many slots a row has.</summary>
        public const int COLUMNS = 3;

        private readonly Bug?[] nodes;
        private readonly DeviceSlot[] slots;

        /// <param name="nodes">The bug on each node, null for none.</param>
        /// <param name="slots">Row by row.</param>
        public Device(IEnumerable<Bug?> nodes, IEnumerable<DeviceSlot> slots, DeviceState state)
        {
            this.nodes = nodes.ToArray();
            this.slots = slots.ToArray();
            State = state;
            if (this.nodes.Length != Bug.NODES || this.slots.Length != ROWS * COLUMNS)
            {
                throw new ArgumentException("A device has seven nodes and twelve slots.");
            }
        }

        public DeviceState State { get; }

        public Bug? OnNode(int node) => nodes[node];

        public DeviceSlot Slot(int row, int column) => slots[row * COLUMNS + column];

        /// <summary>The bug on a seat; null for none.</summary>
        public Bug? At(Seat seat) => seat.IsNode ? OnNode(seat.Node) : Slot(seat.Row, seat.Column).Bug;

        /// <summary>Whether a bug in a slot covers a node, so that a bug can sit there.</summary>
        public bool Reaches(int node) => slots.Any(one => one.Bug?.Covers(node) == true);
    }

    /// <summary>A slot of a device.</summary>
    public readonly struct DeviceSlot
    {
        public DeviceSlot(bool isOpen, Bug? bug, int cost, int output)
        {
            IsOpen = isOpen;
            Bug = bug;
            Cost = cost;
            Output = output;
        }

        /// <summary>A closed one takes no bug, and no screen shows it.</summary>
        public bool IsOpen { get; }

        /// <summary>Null for none.</summary>
        public Bug? Bug { get; }

        /// <summary>
        /// The sum of what the bugs on the nodes that its bug covers cost; 0 without one. What a cast takes follows from
        /// it.
        /// </summary>
        public int Cost { get; }

        /// <summary>What its bug puts out at the lowest power; 0 without one.</summary>
        public int Output { get; }
    }

    /// <summary>A place for a bug in a device.</summary>
    public readonly struct Seat : IEquatable<Seat>
    {
        private Seat(bool isNode, int node, int row, int column)
        {
            IsNode = isNode;
            Node = node;
            Row = row;
            Column = column;
        }

        /// <summary>Whether it is on a node; else it is in a slot.</summary>
        public bool IsNode { get; }

        /// <summary>From 0 to 6; 0 for a slot too.</summary>
        public int Node { get; }

        /// <summary>From 0 to 3; 0 for a node too.</summary>
        public int Row { get; }

        /// <summary>From 0 to 2; 0 for a node too.</summary>
        public int Column { get; }

        public static Seat OnNode(int node) => new Seat(true, node, 0, 0);

        public static Seat InSlot(int row, int column) => new Seat(false, 0, row, column);

        public bool Equals(Seat other) =>
            (IsNode, Node, Row, Column) == (other.IsNode, other.Node, other.Row, other.Column);

        public override bool Equals(object other) => other is Seat seat && Equals(seat);

        public override int GetHashCode() => (IsNode, Node, Row, Column).GetHashCode();

        public override string ToString() => IsNode ? $"node {Node}" : $"slot {Row}, {Column}";
    }

    /// <summary>Whether a battle can do something with a device, and if not, why.</summary>
    public enum DeviceState
    {
        Ready,

        /// <summary>No slot has a bug.</summary>
        SlotsEmpty,

        /// <summary>A slot has a bug that puts nothing out.</summary>
        SlotIdle,

        /// <summary>A row without a bug comes before one that has some.</summary>
        RowSkipped,
    }
}
