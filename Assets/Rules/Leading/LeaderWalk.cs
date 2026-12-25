using System;
using System.Numerics;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>The walk of the one who leads the party, by the player's keys.</summary>
    public sealed class LeaderWalk : ILeaderWalk
    {
        // The line of the console that gives him another box, and how many numbers it has.
        private const string BOX_LINE = "bbox";
        private const int BOX_NUMBERS = 6;

        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Buttons buttons;
        private readonly Func<Level> level;

        /// <param name="console">The commands of the console, which get one that sets his box.</param>
        /// <param name="level">Gives the level being played; null for none.</param>
        public LeaderWalk(
            Clock clock, Holds holds, IKeys keys, ISettings settings, ICommands console, Func<Level> level)
        {
            this.clock = clock;
            this.holds = holds;
            this.level = level;
            buttons = new Buttons(keys, settings);
            console.Add(BOX_LINE, SetBox);
        }

        public ILeaderWalkRun Enter(Level level, IMoversRun movers) =>
            new LeaderWalkRun(level, movers, clock, holds, buttons);

        // A line that has fewer numbers does nothing.
        private void SetBox(ICall call)
        {
            Entity leader = level()?.Leader;
            if (leader != null && call.Count >= BOX_NUMBERS)
            {
                leader.Lowest = Corner(call, 0);
                leader.Highest = Corner(call, BOX_NUMBERS / 2);
            }
        }

        private static Vector3 Corner(ICall call, int first) =>
            new Vector3((float)call.Number(first), (float)call.Number(first + 1), (float)call.Number(first + 2));
    }
}
