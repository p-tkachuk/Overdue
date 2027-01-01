using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The one place that names the classes under test.</summary>
    internal static class FightersUnderTest
    {
        public static IFighters MakeFighters(
            IGameRecords records, IMembers members, IThings things, IDrops drops, IFighterEffects effects,
            Choices choices) =>
            new Fighters(records, members, things, drops, effects, choices);

        public static IBlows MakeBlows(
            IGameRecords records, IMembers members, IThings things, IFighterEffects effects, Dice dice) =>
            new Blows(records, members, things, effects, dice);
    }
}
