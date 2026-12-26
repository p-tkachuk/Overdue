using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>Works out what a device can do.</summary>
    internal sealed class DeviceFigures
    {
        // What a wild bug on a node costs. Any other costs as much as it has nodes.
        private const int COST_OF_WILD = 14;

        private readonly BugFacts facts;

        public DeviceFigures(BugFacts facts)
        {
            this.facts = facts;
        }

        public Device Of(Inside inside)
        {
            var nodes = new Bug?[Bug.NODES];
            for (int node = 0; node < nodes.Length; node++)
            {
                nodes[node] = inside[node];
            }

            var slots = new DeviceSlot[Inside.SLOTS];
            for (int slot = 0; slot < slots.Length; slot++)
            {
                Bug? bug = inside[Bug.NODES + slot];
                slots[slot] = bug is Bug one
                    ? new DeviceSlot(inside.IsOpen(slot), bug, CostOf(one, nodes), OutputOf(one, nodes))
                    : new DeviceSlot(inside.IsOpen(slot), null, 0, 0);
            }

            return new Device(nodes, slots, StateOf(slots));
        }

        private static int CostOf(Bug inSlot, Bug?[] nodes)
        {
            int cost = 0;
            for (int node = 0; node < nodes.Length; node++)
            {
                if (nodes[node] is Bug bug && inSlot.Covers(node))
                {
                    cost += bug.Kind == Bug.WILD ? COST_OF_WILD : bug.Size;
                }
            }

            return cost;
        }

        private int OutputOf(Bug inSlot, Bug?[] nodes)
        {
            int output = 0;
            for (int node = 0; node < nodes.Length; node++)
            {
                if (inSlot.Kind == Bug.WILD && nodes[node]?.Kind != Bug.WILD)
                {
                    return 0;
                }

                if (nodes[node] is Bug bug && inSlot.Covers(node))
                {
                    output += facts.Output(bug, node);
                }
            }

            return output;
        }

        // Goes from the last row to the first, as the last one with a fault counts.
        private static DeviceState StateOf(DeviceSlot[] slots)
        {
            bool isUsedBehind = false;
            for (int row = Device.ROWS - 1; row >= 0; row--)
            {
                bool isUsed = false;
                for (int slot = row * Device.COLUMNS; slot < (row + 1) * Device.COLUMNS; slot++)
                {
                    if (slots[slot].Bug != null && slots[slot].Output == 0)
                    {
                        return DeviceState.SlotIdle;
                    }

                    isUsed |= slots[slot].Bug != null;
                }

                if (isUsedBehind && !isUsed)
                {
                    return DeviceState.RowSkipped;
                }

                isUsedBehind |= isUsed;
            }

            return isUsedBehind ? DeviceState.Ready : DeviceState.SlotsEmpty;
        }
    }
}
