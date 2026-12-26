using Overdue.Chance;
using Overdue.Mystech;

namespace Overdue.Tests
{
    /// <summary>Makes the piece with made-up data, and is the only place that names its class.</summary>
    internal static class SpellsUnderTest
    {
        public static ISpells Make(SpellShelf data, IBugs bugs, Dice dice) => new Spells(data, data, bugs, dice);
    }
}
