using System;
using Overdue.Battles;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class BattleStageUnderTest
    {
        public static IStage Make(
            ILevels levels, IKinds kinds, IGameRecords records, IThings things, IHands hands, Action<string> log) =>
            new BattleStage(levels, kinds, records, things, hands, log);
    }
}
