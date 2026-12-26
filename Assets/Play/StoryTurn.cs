using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a frame that is about what the dialogs change of the story's records. Nobody shows a shop yet, so
    /// the player leaves each at once, and the dialog that has opened it goes on.
    /// </summary>
    internal sealed class StoryTurn
    {
        private readonly IStoryOrders orders;
        private readonly Action<string> log;

        /// <param name="level">Gives the level being played; null while there is none.</param>
        public StoryTurn(Parts parts, IRequests requests, Func<Level> level)
        {
            log = parts.Log;
            var shops = new ShopSystem(parts.Party.Records, parts.Party.Members, parts.Party.Things);
            orders = new StoryOrders(
                parts.Party.Records, parts.Party.Members, parts.Party.Things, shops.Quests, shops.Shops, requests, level,
                parts.DialogCommands, parts.ConsoleCommands, log);
        }

        /// <summary>A story comes, a new one or one of a save. To be asked before its dialogs begin.</summary>
        public void Begin(Story story) => orders.Begin(story);

        /// <summary>One frame of a level, after its dialogs.</summary>
        public void Frame()
        {
            if (orders.Shop != null)
            {
                log($"The shop \"{orders.Shop.Shop.Name}\" is open, and is left at once.");
                orders.LeaveShop();
            }
        }
    }
}
