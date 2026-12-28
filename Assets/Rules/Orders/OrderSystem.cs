using System;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Movers;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>What dialogs and lines of the console tell the characters and things of a level.</summary>
    public sealed class OrderSystem : IOrders
    {
        private readonly ILevels levels;
        private readonly IMembers members;
        private readonly ISettings settings;
        private readonly Holds holds;
        private readonly IRequests requests;
        private readonly Action<string> log;

        // The one that the commands go to; null while there is none.
        private EnteredLevel entered;

        /// <param name="dialogs">The table of the commands of dialogs.</param>
        /// <param name="console">The table of the commands of the console.</param>
        /// <param name="log">Is told of a name that finds nobody.</param>
        public OrderSystem(
            ILevels levels, IModelLights lights, IMembers members, ISettings settings, Holds holds, IRequests requests,
            ICommands dialogs, ICommands console, Action<string> log)
        {
            this.levels = levels;
            this.members = members;
            this.settings = settings;
            this.holds = holds;
            this.requests = requests;
            this.log = log;

            var book = new OrderBook(dialogs, () => entered);
            FindOrders.AddTo(book);
            new HoldOrders(holds).AddTo(book);
            new MakeOrders(levels).AddTo(book);
            PlaceOrders.AddTo(book);
            LookOrders.AddTo(book);
            new LampOrders(lights).AddTo(book);
            new WordOrders().AddTo(book);
            new WalkOrders(dialogs).AddTo(book);
            AfterOrders.AddTo(book);
            PlayOrders.AddTo(book);
            LevelOrders.AddTo(book);
            MemberOrders.AddTo(book);
            new SplitOrders(holds).AddTo(book);

            var consoleBook = new OrderBook(console, () => entered);
            LevelOrders.AddTo(consoleBook);
            ConsoleOrders.AddTo(consoleBook);
        }

        /// <inheritdoc/>
        public IOrdersRun Enter(
            Level level, Story story, bool isNew, IMoversRun movers, IWalksRun walks, ILeaderViewRun view)
        {
            Leave();
            entered = new EnteredLevel(level, movers, walks, view, requests, log, finder =>
                new LevelParties(level, story, walks, finder, levels, members, settings, holds));
            entered.Parties.Enter(isNew);
            return entered;
        }

        /// <inheritdoc/>
        public void Leave()
        {
            entered?.End();
            entered = null;
        }

        /// <inheritdoc/>
        public void EndSplit(Story story) =>
            new PartyRecords(story.Party, members, null).EndSplit(new PartyNumbers(story));
    }
}
