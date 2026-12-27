using System.Collections.Generic;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a tick and of a frame that is about what the party picks up, opens and harvests. There is none of
    /// it in a level that is entered without a story, as there is no party then.
    /// </summary>
    internal sealed class SkillTurn
    {
        private readonly ISkills skills;
        private readonly DialogTurn dialogs;

        // Null while there is no level, and in one without a story.
        private ISkillsRun running;

        public SkillTurn(Parts parts, DialogTurn dialogs, IMachine machine, Clock clock, Holds holds)
        {
            this.dialogs = dialogs;
            skills = new SkillSystem(
                parts.Party.Records, parts.Drops, parts.Magic.Bugs, dialogs.Painter, parts.Settings, parts.Keys,
                machine, clock, holds, parts.DialogCommands, parts.ConsoleCommands, parts.Log);
        }

        /// <summary>To be asked when everybody is in the level, and before its first entry runs.</summary>
        public void Enter(Level level, Story story, PeopleTurn people, LeaderTurn leader)
        {
            if (story != null)
            {
                running = skills.Enter(level, story, dialogs.Running, people.Walking, leader.Ahead);
            }
        }

        /// <summary>To be asked when the windows of the dialogs are closed, and before the walks end.</summary>
        public void Leave()
        {
            skills.Leave();
            running = null;
        }

        /// <summary>The player has chosen something to pick up or to open.</summary>
        public void PickUp(Entity thing) => running?.PickUp(thing);

        /// <summary>One tick, after that of all who walk.</summary>
        public void Tick() => running?.Tick();

        /// <summary>One frame, between that of the dialogs and that of the leader.</summary>
        public void Frame() => running?.Frame();

        /// <summary>Adds the lines that say what was found, over the windows.</summary>
        public void Paint(List<Cutout> to) => running?.Paint(to);
    }
}
