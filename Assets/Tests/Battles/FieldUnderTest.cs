using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The one place that names the class under test.</summary>
    internal static class FieldUnderTest
    {
        public static IField Make() => new BattleField();
    }
}
