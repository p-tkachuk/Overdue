using System.Collections.Generic;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// Where Tab and the arrow keys lead on the bench. Only the arrows between the slots change: they go by which ones
    /// are open, and lead out of a device that has them in one row alone.
    /// </summary>
    internal sealed class BenchWays
    {
        // From each node to the left, right, up and down.
        private static readonly IReadOnlyList<(int Left, int Right, int Up, int Down)> NODES = new[]
        {
            (3, 6, 5, 2), (2, 4, 6, 5), (6, 1, 0, 4), (5, 0, 4, 2), (1, 5, 2, 3), (4, 3, 1, 0), (0, 2, 5, 1),
        };

        private readonly BenchControls controls;

        // How many slots of each row are open.
        private readonly int[] open = new int[Device.ROWS];

        public BenchWays(BenchControls controls)
        {
            this.controls = controls;
            Control box = controls.InBox(0, 0), node = controls.OnNode(0), slot = controls.InSlot(0, 0);
            controls.Bin.Ways = new Ways { Next = controls.Leaf };
            controls.Leaf.Ways = new Ways { Next = box, Before = controls.Bin };
            LayBox(node);
            LayNodes(box, slot);
            for (int row = 0; row < Device.ROWS; row++)
            {
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    controls.InSlot(row, column).Ways = new Ways { Next = controls.Field, Before = node };
                }
            }

            controls.Field.Ways = new Ways { Next = controls.Previous, Before = slot };
            controls.Previous.Ways = new Ways { Next = controls.Next, Before = controls.Field };
            controls.Next.Ways = new Ways { Next = controls.Clear, Before = controls.Previous };
            controls.Clear.Ways = new Ways { Before = controls.Next };
        }

        /// <summary>Lays the ways between the slots of a device anew.</summary>
        /// <param name="outside">
        /// Where they lead up and down when no other row has an open slot; null for nowhere.
        /// </param>
        public void Lay(Device inside, Control outside)
        {
            for (int row = 0; row < Device.ROWS; row++)
            {
                open[row] = OpenIn(inside, row);
            }

            for (int row = 0; row < Device.ROWS; row++)
            {
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    Ways ways = controls.InSlot(row, column).Ways;
                    bool isOpen = column < open[row];
                    ways.Left = isOpen ? controls.InSlot(row, (column + open[row] - 1) % open[row]) : null;
                    ways.Right = isOpen ? controls.InSlot(row, (column + 1) % open[row]) : null;
                    ways.Up = isOpen ? Across(row, column, Device.ROWS - 1) ?? outside : null;
                    ways.Down = isOpen ? Across(row, column, 1) ?? outside : null;
                }
            }
        }

        /// <summary>How many slots of a row are open. They are the first ones.</summary>
        public static int OpenIn(Device inside, int row)
        {
            int count = 0;
            for (int column = 0; column < Device.COLUMNS; column++)
            {
                count += inside.Slot(row, column).IsOpen ? 1 : 0;
            }

            return count;
        }

        private void LayBox(Control node)
        {
            const int ROWS = BenchControls.BOX_ROWS, COLUMNS = BugBox.PLACES;
            for (int row = 0; row < ROWS; row++)
            {
                for (int column = 0; column < COLUMNS; column++)
                {
                    controls.InBox(row, column).Ways = new Ways
                    {
                        Next = node,
                        Before = controls.Leaf,
                        Left = controls.InBox(row, (column + COLUMNS - 1) % COLUMNS),
                        Right = controls.InBox(row, (column + 1) % COLUMNS),
                        Up = controls.InBox((row + ROWS - 1) % ROWS, column),
                        Down = controls.InBox((row + 1) % ROWS, column),
                    };
                }
            }
        }

        private void LayNodes(Control box, Control slot)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                controls.OnNode(node).Ways = new Ways
                {
                    Next = slot,
                    Before = box,
                    Left = controls.OnNode(NODES[node].Left),
                    Right = controls.OnNode(NODES[node].Right),
                    Up = controls.OnNode(NODES[node].Up),
                    Down = controls.OnNode(NODES[node].Down),
                };
            }
        }

        /// <summary>
        /// The slot in the nearest other row with an open one, in the same column or the last one of a shorter row.
        /// </summary>
        /// <param name="step">1 to look downwards, and one less than there are rows to look upwards.</param>
        /// <returns>Null when no other row has one.</returns>
        private Control Across(int row, int column, int step)
        {
            for (int other = (row + step) % Device.ROWS; other != row; other = (other + step) % Device.ROWS)
            {
                if (open[other] > 0)
                {
                    return controls.InSlot(other, column < open[other] ? column : open[other] - 1);
                }
            }

            return null;
        }
    }
}
