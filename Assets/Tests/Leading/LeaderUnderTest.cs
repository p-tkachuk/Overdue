using System;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>What the tests test. This is the only place that knows how it is made.</summary>
    internal static class LeaderUnderTest
    {
        public static ILeaderWalk Create(
            Clock clock, Holds holds, IKeys keys, ISettings settings, ICommands console, Func<Level> level) =>
            new LeaderWalk(clock, holds, keys, settings, console, level);

        public static ILeaderView Create(
            Clock clock, Holds holds, Views views, Pointer pointer, ISettings settings, ICommands console) =>
            new LeaderView(clock, holds, views, pointer, settings, console);

        /// <summary>The finished part that says what is in the way.</summary>
        public static ICollision Space() => new Spaces();
    }
}
