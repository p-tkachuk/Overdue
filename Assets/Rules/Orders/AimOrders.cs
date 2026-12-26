using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Particles;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Orders
{
    /// <summary>What the shooting games in the dialogs are made of: aiming, flying and meeting.</summary>
    public sealed class AimOrders : IAimOrders
    {
        private readonly IRequests requests;
        private readonly Action<string> log;

        // The one that the commands go to; null while there is none.
        private AimedLevel entered;

        /// <param name="shown">Has the view of the last picture.</param>
        /// <param name="dialogs">The table of the commands of dialogs.</param>
        /// <param name="log">Is told of what a line gets wrong.</param>
        public AimOrders(
            Shown shown, Clock clock, IParticles particles, IRequests requests, ICommands dialogs, Action<string> log)
        {
            this.requests = requests;
            this.log = log;

            var book = new AimBook(dialogs, () => entered);
            WayOrders.AddTo(book);
            new PictureOrders(shown, clock).AddTo(book);
            FlightOrders.AddTo(book);
            PairOrders.AddTo(book);
            new PlumeOrders(particles).AddTo(book);
        }

        /// <inheritdoc/>
        public IAimOrdersRun Enter(Level level, Story story)
        {
            entered = new AimedLevel(level, story, requests, log);
            entered.Flights.GoOn();
            return entered;
        }

        /// <inheritdoc/>
        public void Leave() => entered = null;
    }
}
