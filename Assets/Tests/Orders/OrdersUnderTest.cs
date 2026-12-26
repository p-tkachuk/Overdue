using System;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Orders;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class OrdersUnderTest
    {
        public static IOrders Create(
            ILevels levels, IModelLights lights, Holds holds, IRequests requests, ICommands dialogs, ICommands console,
            Action<string> log) =>
            new OrderSystem(levels, lights, holds, requests, dialogs, console, log);
    }
}
