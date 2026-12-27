using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>The one place that names the classes under test.</summary>
    internal static class FightersUnderTest
    {
        public static IFighters MakeFighters(
            IGameRecords records, IMembers members, IThings things, IDrops drops, IFighterEffects effects) =>
            new Fighters(records, members, things, drops, effects);

        public static IBlows MakeBlows(
            IGameRecords records, IMembers members, IThings things, IFighterEffects effects, Dice dice) =>
            new Blows(records, members, things, effects, dice);
    }
}
