using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>All that the commands of the shooting games need of the level that was entered last.</summary>
    internal sealed class AimedLevel : IAimOrdersRun
    {
        public AimedLevel(Level level, Story story, IRequests requests, Action<string> log)
        {
            Level = level;
            Story = story;
            Finder = new Finder(level);
            Mistakes = new Mistakes(log);
            Meetings = new Meetings(level, story, requests);
            Flights = new Flights(level, Meetings);
        }

        public Level Level { get; }

        public Story Story { get; }

        public Finder Finder { get; }

        public Mistakes Mistakes { get; }

        public Meetings Meetings { get; }

        public Flights Flights { get; }

        /// <inheritdoc/>
        public void Tick(Entity entity) => Flights.Tick(entity);

        /// <inheritdoc/>
        public void Meet(Entity one, Entity other)
        {
            if (one != null && other != null)
            {
                Meetings.Meet(one, other);
            }
        }
    }
}
