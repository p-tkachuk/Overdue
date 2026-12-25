using System;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>What the tests test. This is the only place that knows how it is made.</summary>
    internal static class LeaderUnderTest
    {
        public static ILeaderWalk Create(
            Clock clock, Holds holds, IKeys keys, ISettings settings, ICommands console, Func<Level> level) =>
            new LeaderWalk(clock, holds, keys, settings, console, level);

        /// <summary>The finished part that says what is in the way.</summary>
        public static ICollision Space() => new Spaces();
    }
}
