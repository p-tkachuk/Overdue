using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Leading
{
    /// <summary>What the player points at and chooses, for one level after the other.</summary>
    public sealed class LeaderAhead : ILeaderAhead
    {
        private const string CHOOSE_AHEAD = "selectforward";
        private const string OFF = "0";

        private readonly Clock clock;
        private readonly Holds holds;
        private readonly Views views;
        private readonly Pointer pointer;
        private readonly FloatingPointer floating;
        private readonly IKeys keys;
        private readonly ISettings settings;
        private readonly IRequests requests;

        // The level that the line of the console is for; null before the first.
        private LeaderAheadRun run;

        public LeaderAhead(
            Clock clock, Holds holds, Views views, Pointer pointer, FloatingPointer floating, IKeys keys,
            ISettings settings, ICommands console, IRequests requests)
        {
            this.clock = clock;
            this.holds = holds;
            this.views = views;
            this.pointer = pointer;
            this.floating = floating;
            this.keys = keys;
            this.settings = settings;
            this.requests = requests;
            settings.Add(LeaderAheadRun.WITHOUT_POINTER, OFF);
            settings.Add(LeaderAheadRun.WITH_TRAIL, OFF);
            console.Add(CHOOSE_AHEAD, _ => run?.ChooseAhead());
        }

        public ILeaderAheadRun Enter(Level level, IMoversRun movers)
        {
            settings.Set(LeaderAheadRun.WITHOUT_POINTER, OFF);
            run = new LeaderAheadRun(
                level, movers, clock, holds, views, pointer, new PointerFlight(floating), keys, settings, requests);
            return run;
        }
    }
}
