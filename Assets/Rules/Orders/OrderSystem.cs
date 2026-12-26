using System;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Movers;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>What dialogs and lines of the console tell the characters and things of a level.</summary>
    public sealed class OrderSystem : IOrders
    {
        private readonly IRequests requests;
        private readonly Action<string> log;

        // The one that the commands go to; null while there is none.
        private EnteredLevel entered;

        /// <param name="dialogs">The table of the commands of dialogs.</param>
        /// <param name="console">The table of the commands of the console.</param>
        /// <param name="log">Is told of a name that finds nobody.</param>
        public OrderSystem(
            ILevels levels, IModelLights lights, Holds holds, IRequests requests, ICommands dialogs, ICommands console,
            Action<string> log)
        {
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

            var consoleBook = new OrderBook(console, () => entered);
            LevelOrders.AddTo(consoleBook);
            ConsoleOrders.AddTo(consoleBook);
        }

        /// <inheritdoc/>
        public IOrdersRun Enter(Level level, IMoversRun movers, IWalksRun walks, ILeaderViewRun view)
        {
            Leave();
            entered = new EnteredLevel(level, movers, walks, view, requests, log);
            return entered;
        }

        /// <inheritdoc/>
        public void Leave()
        {
            entered?.End();
            entered = null;
        }
    }
}
