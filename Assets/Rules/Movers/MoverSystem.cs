using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>What moves by itself, for one level after the other.</summary>
    public sealed class MoverSystem : IMovers
    {
        private readonly IRequests requests;
        private readonly IMachine machine;
        private readonly Choices choices;

        public MoverSystem(IRequests requests, IMachine machine, Choices choices)
        {
            this.requests = requests;
            this.machine = machine;
            this.choices = choices;
        }

        public IMoversRun Enter(Level level) => new MoversRun(level, requests, machine, choices);
    }
}
