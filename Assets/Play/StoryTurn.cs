using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Orders;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Screens;
using Overdue.Shops;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Play
{
    /// <summary>
    /// What the dialogs change of the story's records, among them the shop that they have opened, and the signs that tell
    /// the player of it.
    /// </summary>
    internal sealed class StoryTurn
    {
        private readonly Game game;
        private readonly IMembers members;
        private readonly ISigns signs;

        /// <param name="isAnswerWanted">Whether a dialog waits for the player, or a shop that it has opened.</param>
        public StoryTurn(
            Game game, Parts parts, IRequests requests, IPainter painter, IMachine machine, Func<bool> isAnswerWanted)
        {
            this.game = game;
            members = parts.Party.Members;
            var shops = new ShopSystem(parts.Party.Records, parts.Party.Members, parts.Party.Things, parts.Choices);
            Orders = new StoryOrders(
                parts.Party.Records, parts.Party.Members, parts.Party.Things, shops.Quests, shops.Shops, requests,
                () => game.Level, parts.DialogCommands, parts.ConsoleCommands, parts.Log);
            Quests = shops.Quests;
            signs = new Signs(Orders, painter, parts.Texts, machine, game.Clock, game.Holds, isAnswerWanted);
        }

        /// <summary>Has the shop in which the player is.</summary>
        public IStoryOrders Orders { get; }

        /// <summary>Knows what there is to do.</summary>
        public IQuests Quests { get; }

        /// <summary>A story comes, a new one or one of a save. To be asked before its dialogs begin.</summary>
        public void Begin(Story story)
        {
            Orders.Begin(story);
            signs.Begin(story);
        }

        /// <summary>
        /// Nobody keeps more health than he can have, whatever a dialog has given him. Asked in every frame without a
        /// battle, behind the dialogs. Not without a story.
        /// </summary>
        public void Limit() => members.Limit(game.Story.Party);

        /// <summary>
        /// One frame of what the player is told, behind all who can change the records. Not without a story.
        /// </summary>
        public void Tell() => signs.Frame();

        public void Paint(List<Cutout> to) => signs.Paint(to);
    }
}
