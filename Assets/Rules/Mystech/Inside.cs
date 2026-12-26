using System;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>
    /// What is inside a device, to be changed and then kept with it. The seats have places here in the order of a save:
    /// the nodes first, and then the slots row by row.
    /// </summary>
    internal sealed class Inside
    {
        public const int SLOTS = Device.ROWS * Device.COLUMNS;
        public const int PLACES = Bug.NODES + SLOTS;

        /// <summary>The place of a bug that does not sit here.</summary>
        public const int NOWHERE = -1;

        private readonly Bug?[] bugs = new Bug?[PLACES];
        private readonly bool[] isOpen = new bool[SLOTS];

        /// <param name="number">By which bugs name the device; 0 when it has none yet.</param>
        /// <param name="bytes">What a save had of it; null for a new one. Nobody writes into them.</param>
        public Inside(int number = 0, byte[] bytes = null)
        {
            Number = number;
            Bytes = bytes;
        }

        public int Number { get; set; }

        public byte[] Bytes { get; }

        /// <summary>The bug in a place; null for none.</summary>
        public Bug? this[int place]
        {
            get => bugs[place];
            set => bugs[place] = value;
        }

        public static int PlaceOf(Seat seat) =>
            seat.IsNode ? seat.Node : Bug.NODES + seat.Row * Device.COLUMNS + seat.Column;

        /// <summary>Where a bug like this one sits.</summary>
        public int PlaceOf(Bug bug) => Array.FindIndex(bugs, one => one is Bug here && here.Equals(bug));

        /// <summary>Where a bug of the box sits.</summary>
        public int PlaceOf(BoxedBug bug) => Number != 0 && bug.Device == Number ? PlaceOf(bug.Bug) : NOWHERE;

        /// <param name="slot">From 0 on, row by row.</param>
        public bool IsOpen(int slot) => isOpen[slot];

        /// <summary>Opens a slot or closes it. The bug of one that is closed comes out.</summary>
        public void SetOpen(int slot, bool open)
        {
            isOpen[slot] = open;
            if (!open)
            {
                bugs[Bug.NODES + slot] = null;
            }
        }

        /// <summary>Whether a bug in a slot covers a node.</summary>
        /// <param name="but">The place of a bug that does not count.</param>
        public bool Covers(int node, int but = NOWHERE)
        {
            for (int place = Bug.NODES; place < PLACES; place++)
            {
                if (place != but && bugs[place] is Bug bug && bug.Covers(node))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a bug of a kind sits on a node.</summary>
        /// <param name="but">A place that does not count.</param>
        /// <param name="orBut">Another one.</param>
        public bool HasOnNode(int? kind, int but, int orBut)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                if (node != but && node != orBut && bugs[node] is Bug bug && bug.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes out the bugs on nodes that no bug in a slot covers.</summary>
        public void DropUncovered()
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                if (!Covers(node))
                {
                    bugs[node] = null;
                }
            }
        }
    }
}
