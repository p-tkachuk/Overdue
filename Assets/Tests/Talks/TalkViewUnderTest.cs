using Overdue.Asking;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Showing;
using Overdue.Talks;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class TalkViewUnderTest
    {
        public static ITalkView Create(
            IGameFiles files, Clock clock, Holds holds, Views views, Pointer pointer, ILens lens, ICommands dialogs,
            ICommands console) => new TalkView(files, clock, holds, views, pointer, lens, dialogs, console);
    }
}
