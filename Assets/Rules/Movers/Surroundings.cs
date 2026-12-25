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
            People = new People(level);
            Carriage = new Carriage(level, People);
            Lookout = new Lookout(level, People);
            Corners = new Corners(level);
            Names = new Names(level);
            Roster = new Roster();
            Later = new Later(this);
        }

        public Level Level { get; }

        public IRequests Requests { get; }

        public IMachine Machine { get; }

        public Choices Choices { get; }

        public People People { get; }

        public Carriage Carriage { get; }

        public Lookout Lookout { get; }

        public Corners Corners { get; }

        public Names Names { get; }

        public Roster Roster { get; }

        public Later Later { get; }

        public long Now => Level.Ticks;

        /// <summary>Whether nobody has taken it out of the level.</summary>
        public bool IsThere(Entity entity) => Level.Find(entity.Number) == entity;

        /// <summary>Whether it is the leader of the party.</summary>
        /// <param name="who">Null for nobody.</param>
        public bool IsLeader(Entity who) => who != null && who == Level.Leader;
    }
}
