using System;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Orders;
using Overdue.Parties;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class OrdersUnderTest
    {
        public static IOrders Create(
            ILevels levels, IModelLights lights, IMembers members, ISettings settings, Holds holds, IRequests requests,
            ICommands dialogs, ICommands console, Action<string> log) =>
            new OrderSystem(levels, lights, members, settings, holds, requests, dialogs, console, log);
    }
}
