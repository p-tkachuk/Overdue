using System;
using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;
using Overdue.Walks;

namespace Overdue.Skills
{
    /// <summary>What the party picks up and harvests, for one level after the other.</summary>
    public sealed class SkillSystem : ISkills
    {
        private readonly IGameRecords records;
        private readonly IDrops drops;
        private readonly IBugs bugs;
        private readonly IPainter painter;
        private readonly ISettings settings;
        private readonly IKeys keys;
        private readonly IMachine machine;
        private readonly Clock clock;
        private readonly Holds holds;
        private readonly ICommands dialogCommands;
        private readonly Action<string> log;

        // Null while no level is entered.
        private SkillRun run;

        /// <param name="dialogs">Takes the commands that the lines of dialogs have.</param>
        /// <param name="console">Takes those of the console.</param>
        /// <param name="log">Takes a line about what a dialog gets wrong.</param>
        public SkillSystem(
            IGameRecords records, IDrops drops, IBugs bugs, IPainter painter, ISettings settings, IKeys keys,
            IMachine machine, Clock clock, Holds holds, ICommands dialogs, ICommands console, Action<string> log)
        {
            this.records = records;
            this.drops = drops;
            this.bugs = bugs;
            this.painter = painter;
            this.settings = settings;
            this.keys = keys;
            this.machine = machine;
            this.clock = clock;
            this.holds = holds;
            dialogCommands = dialogs;
            this.log = log;

            dialogs.Add(SkillRun.PICK_UP, call => run?.PickUp(call));
            dialogs.Add(Harvest.GET_BUG, call => run?.GetBug(call));
            dialogs.Add("getflower", call => run?.GetFlower());
            dialogs.Add("checkgamestate", call => run?.CheckGameState(call));
            dialogs.Add("getbuttonstate", call => run?.GetButtonState(call));
            console.Add("reset", call => run?.Reset(call));
            console.Add("setmousepos", call => run?.SetPointer(call));
        }

        public ISkillsRun Enter(
            Level level, Story story, IDialogsRun dialogs, IWalksRun walks, ILeaderAheadRun ahead)
        {
            Leave();
            var missing = new MissingLog(log);
            var screen = new FoundLines(painter, machine, clock);
            var takings = new Takings(
                level, story, records, new Contents(drops, bugs, story, dialogs),
                new ThingView(dialogCommands, dialogs), walks, holds, settings, dialogs, screen);
            var harvest = new Harvest(level, story, bugs, dialogs, missing);
            run = new SkillRun(level, dialogs, ahead, holds, keys, machine, takings, harvest, screen, missing);
            return run;
        }

        public void Leave()
        {
            run?.End();
            run = null;
        }
    }
}
