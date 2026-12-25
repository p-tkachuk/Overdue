using Overdue.Asking;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>
    /// Walks the people of the streets along the paths of a map. For each level it reads the corners once and has
    /// everybody begin somewhere; after that <see cref="WalkersRun"/> goes on with them.
    /// </summary>
    public sealed class Walkers : IWalks
    {
        private readonly Dice dice;
        private readonly IRequests requests;
        private readonly Holds holds;

        public Walkers(Dice dice, IRequests requests, Holds holds)
        {
            this.dice = dice;
            this.requests = requests;
            this.holds = holds;
        }

        /// <inheritdoc/>
        public IWalksRun Enter(Level level, IMoversRun movers)
        {
            var paths = new Paths(level);
            var footing = new Footing(level.Space);
            new Beginnings(paths, footing, dice).Begin(level);
            return new WalkersRun(level, movers, requests, holds, paths, footing);
        }
    }
}
