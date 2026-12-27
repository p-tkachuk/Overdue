using System;
using Overdue.Asking;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class BattleCommandsUnderTest
    {
        public static IBattleCommands Make(
            ICommands dialogs, ICommands console, IRequests requests, IGameRecords records, IThings things,
            IFighterEffects effects, IBattleView view, IBattleMarks marks, Action<string> log) =>
            new BattleCommands(dialogs, console, requests, records, things, effects, view, marks, log);
    }
}
