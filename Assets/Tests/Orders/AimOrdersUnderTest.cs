using System;
using Overdue.Asking;
using Overdue.Orders;
using Overdue.Particles;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class AimOrdersUnderTest
    {
        public static IAimOrders Create(
            Shown shown, Clock clock, IParticles particles, IRequests requests, ICommands dialogs,
            Action<string> log) =>
            new AimOrders(shown, clock, particles, requests, dialogs, log);
    }
}
