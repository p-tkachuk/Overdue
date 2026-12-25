using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>What the tests test. This is the only place that knows how it is made.</summary>
    internal static class AheadUnderTest
    {
        public static ILeaderAhead Create(
            Clock clock, Holds holds, Views views, Pointer pointer, FloatingPointer floating, IKeys keys,
            ISettings settings, ICommands console, IRequests requests) =>
            new LeaderAhead(clock, holds, views, pointer, floating, keys, settings, console, requests);

        /// <summary>The finished part that says what is in the way.</summary>
        public static ICollision Space() => new Spaces();
    }
}
