using System;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>How well the colour of a member goes with a row of a device.</summary>
    internal sealed class RowLimits
    {
        /// <summary>
        /// The highest limit. With it a row can be used 8 times at once, and half as many times with each one lower.
        /// </summary>
        public const int MOST = 4;

        private readonly SpellColours colours;
        private readonly IGameRecords records;

        public RowLimits(SpellColours colours, IGameRecords records)
        {
            this.colours = colours;
            this.records = records;
        }

        /// <param name="row">One that has a bug in a slot.</param>
        /// <returns>From 0, with which he cannot use the row at all, to <see cref="MOST"/>.</returns>
        public int Of(DeviceRow row, Member user)
        {
            if (!(SpellColours.Of(records.Find(user.Name)) is int colour))
            {
                return 0;
            }

            int limit = MOST;
            foreach (Bug bug in row.Bugs)
            {
                limit = Math.Min(limit, colours.LimitOf(colour, bug));
            }

            return limit;
        }
    }
}
