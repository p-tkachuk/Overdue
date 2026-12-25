using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>What the things of a level have in common.</summary>
    internal sealed class Surroundings
    {
        public Surroundings(Level level, IRequests requests, IMachine machine, Choices choices)
        {
            Level = level;
            Requests = requests;
            Machine = machine;
            Choices = choices;
            var people = new People(level);
            Carriage = new Carriage(level, people);
            Lookout = new Lookout(level, people);
            Names = new Names(level);
        }

        public Level Level { get; }

        public IRequests Requests { get; }

        public IMachine Machine { get; }

        public Choices Choices { get; }

        public Carriage Carriage { get; }

        public Lookout Lookout { get; }

        public Names Names { get; }

        public long Now => Level.Ticks;

        /// <summary>Whether nobody has taken it out of the level.</summary>
        public bool IsThere(Entity entity) => Level.Find(entity.Number) == entity;
    }
}
