using Overdue.Battles;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The one place that names the class under test.</summary>
    internal static class BattleViewUnderTest
    {
        public static IBattleView Make(Views views, Holds holds, ILens lens) => new BattleView(views, holds, lens);
    }
}
