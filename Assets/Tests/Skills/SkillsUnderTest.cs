using System;
using Overdue.Asking;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Skills;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class SkillsUnderTest
    {
        public static ISkills Create(
            IGameRecords records, IDrops drops, IBugs bugs, IPainter painter, ISettings settings, IKeys keys,
            IMachine machine, Clock clock, Holds holds, ICommands dialogs, ICommands console, Action<string> log) =>
            new SkillSystem(
                records, drops, bugs, painter, settings, keys, machine, clock, holds, dialogs, console, log);

        public static IDrops CreateDrops(IGameRecords records, IThings things, Dice dice) =>
            new DropTable(records, things, dice);
    }
}
