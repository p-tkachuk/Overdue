using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Shops;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>What dialogs read and change of the story's records.</summary>
    public sealed class StoryOrders : IStoryOrders
    {
        private readonly IShops shops;
        private readonly IRequests requests;
        private readonly Action<string> log;

        // The one that the commands go to; null before the first.
        private BegunStory begun;

        /// <param name="level">Gives the level being played; null while there is none.</param>
        /// <param name="dialogs">The table of the commands of dialogs.</param>
        /// <param name="console">The table of the commands of the console.</param>
        /// <param name="log">Is told of a name that means nothing.</param>
        public StoryOrders(
            IGameRecords records, IMembers members, IThings things, IQuests quests, IShops shops, IRequests requests,
            Func<Level> level, ICommands dialogs, ICommands console, Action<string> log)
        {
            this.shops = shops;
            this.requests = requests;
            this.log = log;

            var whom = new Whom(level);
            var book = new StoryBook(dialogs, () => begun, whom);
            new ThingOrders(things).AddTo(book);
            MoneyOrders.AddTo(book);
            new QuestOrders(quests).AddTo(book);
            new ShopOrders(shops).AddTo(book);
            PartyOrders.AddTo(book);
            new FigureOrders(things).AddTo(book);
            new ShieldOrders(records, things).AddTo(book);
            new ExperienceOrders(members).AddTo(book);
            new SkillOrders(members).AddTo(book);
            BattleOrders.AddTo(book);

            BattleOrders.AddForgettingTo(new StoryBook(console, () => begun, whom));
        }

        /// <inheritdoc/>
        public IShopVisit Shop => begun?.Shop.Visit;

        /// <inheritdoc/>
        public void Begin(Story story) => begun = new BegunStory(story, shops, requests, log);

        /// <inheritdoc/>
        public void LeaveShop() => begun?.Shop.Leave();

        /// <inheritdoc/>
        public bool TakeNews()
        {
            bool isNews = begun != null && begun.HasNews;
            if (isNews)
            {
                begun.HasNews = false;
            }

            return isNews;
        }
    }
}
