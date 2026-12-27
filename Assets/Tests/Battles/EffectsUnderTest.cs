using Overdue.Battles;
using Overdue.Chance;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>The one place that names the class under test.</summary>
    internal static class EffectsUnderTest
    {
        public static IFighterEffects Make(IGameRecords records, IThings things, IMembers members, Dice dice) =>
            new FighterEffects(records, things, members, dice);
    }
}
