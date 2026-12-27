using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// What the dialogs change of the story's records, among them the shop that they have opened.
    /// </summary>
    internal sealed class StoryTurn
    {
        /// <param name="level">Gives the level being played; null while there is none.</param>
        public StoryTurn(Parts parts, IRequests requests, Func<Level> level)
        {
            var shops = new ShopSystem(parts.Party.Records, parts.Party.Members, parts.Party.Things);
            Orders = new StoryOrders(
                parts.Party.Records, parts.Party.Members, parts.Party.Things, shops.Quests, shops.Shops, requests, level,
                parts.DialogCommands, parts.ConsoleCommands, parts.Log);
        }

        /// <summary>Has the shop in which the player is.</summary>
        public IStoryOrders Orders { get; }

        /// <summary>A story comes, a new one or one of a save. To be asked before its dialogs begin.</summary>
        public void Begin(Story story) => Orders.Begin(story);
    }
}
