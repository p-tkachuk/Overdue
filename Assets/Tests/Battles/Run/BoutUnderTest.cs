using System;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class BoutUnderTest
    {
        public static IBattles Make(
            BattlePieces pieces, IMembers members, IGameRecords records, IScenes scenes, IMusic levelMusic,
            IMusic battleMusic, Holds holds, Views views, Clock clock, Dice dice, Action<string> log) =>
            new BattleSystem(pieces, members, records, scenes, levelMusic, battleMusic, holds, views, clock, dice, log);
    }
}
