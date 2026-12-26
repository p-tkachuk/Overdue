using System;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What a device is worth, by itself and to somebody.</summary>
    internal sealed class DeviceWorth
    {
        private const float FULL = 100f;

        // The most that a device can have of harmony when its bugs are not all wild.
        private const double USUAL_HARMONY = 90.0;

        private const float AFFINITY_FOR_EACH = FULL / RowLimits.MOST;

        private const double HARMONY_SHARE = 0.2;
        private const double AFFINITY_SHARE = 0.4;
        private const double POWER_SHARE = 0.4;

        // Which nodes a wild bug has makes no difference to what it puts out.
        private static readonly Bug ANY_WILD = new Bug(Bug.WILD, Nodes.All);

        // By what a row puts out.
        private readonly EvenGrowth power = new EvenGrowth(
            new double[] { 0, 20, 100, 200, 400, 600, 1200 }, new double[] { 0, 15, 30, 45, 60, 75, 90 });

        private readonly RowLimits limits;
        private readonly IBugs bugs;

        public DeviceWorth(RowLimits limits, IBugs bugs)
        {
            this.limits = limits;
            this.bugs = bugs;
        }

        public DeviceBars Bars(Device device)
        {
            DeviceRow strongest = null;
            foreach (DeviceRow row in DeviceRow.Of(device))
            {
                if (row.Output > (strongest?.Output ?? 0))
                {
                    strongest = row;
                }
            }

            return strongest == null ? default
                : IsWild(device) ? new DeviceBars(FULL, FULL)
                : new DeviceBars((float)power.At(strongest.Output), HarmonyOf(strongest));
        }

        public float Affinity(Device device, Member user)
        {
            int limit = 0;
            foreach (DeviceRow row in DeviceRow.Of(device))
            {
                if (row.Output > 0)
                {
                    limit = Math.Max(limit, limits.Of(row, user));
                }
            }

            return limit * AFFINITY_FOR_EACH;
        }

        /// <summary>All of it in one number; null when no row puts anything out.</summary>
        public float? Sum(Device device, Member user)
        {
            if (!DeviceRow.Of(device).Any(row => row.Output > 0))
            {
                return null;
            }

            DeviceBars bars = Bars(device);
            return (float)Math.Floor(
                HARMONY_SHARE * bars.Harmony + AFFINITY_SHARE * Affinity(device, user) + POWER_SHARE * bars.Power);
        }

        // Whether it has a wild bug in a slot and one on every node.
        private static bool IsWild(Device device) =>
            DeviceRow.Of(device).Any(row => row.Bugs.Any(bug => bug.Kind == Bug.WILD))
            && Enumerable.Range(0, Bug.NODES).All(node => device.OnNode(node)?.Kind == Bug.WILD);

        private float HarmonyOf(DeviceRow row)
        {
            int most = 0;
            foreach (Bug bug in row.Bugs)
            {
                for (int node = 0; node < Bug.NODES; node++)
                {
                    most += bug.Kind != Bug.WILD && bug.Covers(node) ? bugs.Output(ANY_WILD, node) : 0;
                }
            }

            return most > 0 ? (float)Math.Min(USUAL_HARMONY * row.Output / most, FULL) : 0f;
        }
    }
}
