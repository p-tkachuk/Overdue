using System.Collections.Generic;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>One row of a device: the bugs in its slots, and those on the nodes that they cover.</summary>
    internal sealed class DeviceRow
    {
        // How many times a slot with a wild bug counts when it comes to the cost.
        private const int WILD_COST = 4;

        private readonly Device device;
        private readonly List<Bug> bugs = new List<Bug>(Device.COLUMNS);
        private readonly List<int> outputs = new List<int>(Device.COLUMNS);

        public DeviceRow(Device device, int number)
        {
            this.device = device;
            Number = number;
            for (int column = 0; column < Device.COLUMNS; column++)
            {
                DeviceSlot slot = device.Slot(number, column);
                if (slot.Bug is Bug bug)
                {
                    bugs.Add(bug);
                    outputs.Add(slot.Output);
                    Output += slot.Output;
                    Cost += bug.Kind == Bug.WILD ? slot.Cost * WILD_COST : slot.Cost;
                }
            }
        }

        /// <summary>From 0 to 3.</summary>
        public int Number { get; }

        /// <summary>The bugs in its slots, in their order.</summary>
        public IReadOnlyList<Bug> Bugs => bugs;

        public bool HasBugs => bugs.Count > 0;

        /// <summary>What its slots put out together, of whatever kinds.</summary>
        public int Output { get; }

        /// <summary>What it takes to use it once.</summary>
        public int Cost { get; }

        /// <summary>The rows that have a bug in a slot.</summary>
        public static IEnumerable<DeviceRow> Of(Device device) => Enumerable.Range(0, Device.ROWS)
            .Select(number => new DeviceRow(device, number)).Where(row => row.HasBugs);

        /// <summary>What its slots with bugs of one kind put out together.</summary>
        public int OutputOf(int kind)
        {
            int output = 0;
            for (int at = 0; at < bugs.Count; at++)
            {
                output += bugs[at].Kind == kind ? outputs[at] : 0;
            }

            return output;
        }

        /// <summary>The bugs on the nodes that its slots cover: each one once for each slot that covers it.</summary>
        public IEnumerable<(Bug Bug, int Node)> Feeders()
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                if (device.OnNode(node) is Bug feeder)
                {
                    foreach (Bug bug in bugs)
                    {
                        if (bug.Covers(node))
                        {
                            yield return (feeder, node);
                        }
                    }
                }
            }
        }
    }
}
