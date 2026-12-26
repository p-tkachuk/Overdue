using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Parties;
using Overdue.Shops;

namespace Overdue.Tests
{
    /// <summary>Makes what the tests are about.</summary>
    internal static class StoryOrdersUnderTest
    {
        public static IStoryOrders Create(
            IGameRecords records, IMembers members, IThings things, IQuests quests, IShops shops, IRequests requests,
            Func<Level> level, ICommands dialogs, ICommands console, Action<string> log) =>
            new StoryOrders(records, members, things, quests, shops, requests, level, dialogs, console, log);
    }
}
