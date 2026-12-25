using Overdue.Asking;
using Overdue.Movers;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class MoversUnderTest
    {
        public static IMovers Create(IRequests requests, IMachine machine, Choices choices) =>
            new MoverSystem(requests, machine, choices);
    }
}
