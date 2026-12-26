using Overdue.Asking;
using Overdue.Holding;
using Overdue.Talks;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class TalksUnderTest
    {
        public static ITalks Create(Holds holds, ICommands dialogs) => new TalkSystem(holds, dialogs);
    }
}
