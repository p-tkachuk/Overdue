using Overdue.Asking;
using Overdue.Chance;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about, and what it stands on.</summary>
    internal static class WalksUnderTest
    {
        public static IWalks Create(Dice dice, IRequests requests, Holds holds) =>
            new Walkers(dice, requests, holds);

        public static ICollision Space() => new Spaces();
    }
}
