using System;
using System.Collections.Generic;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Movers
{
    /// <summary>Makes what the class of each entity says, and puts doors together that move as one.</summary>
    internal sealed class Workshop
    {
        private const string CLASS = "classname";
        private const string TEAM = "team";

        private readonly List<Thing> things = new List<Thing>();
        private readonly Dictionary<string, Team> teams = new Dictionary<string, Team>(StringComparer.Ordinal);
        private readonly Corners corners;

        public Workshop(Level level, IRequests requests, IMachine machine, Choices choices)
        {
            corners = new Corners(level);
            Around = new Surroundings(level, requests, machine, choices);
            foreach (Entity entity in level.Entities)
            {
                string name = Wording.TextOf(entity, CLASS);
                if (name == Corners.CLASS)
                {
                    corners.Add(entity);
                }
                else if (Make(name, entity) is Thing thing)
                {
                    things.Add(thing);
                    Around.Names.Add(thing);
                }
            }
        }

        public Surroundings Around { get; }

        /// <summary>In the order of their numbers.</summary>
        public IReadOnlyList<Thing> Things => things;

        private Thing Make(string name, Entity entity)
        {
            switch (name)
            {
                case "func_door":
                    return JoinTeam(new Door(entity, new SlidingWay(entity, Around.Choices), Around));
                case "func_door_rotating":
                    return JoinTeam(new Door(entity, new TurningWay(entity, Around.Level), Around));
                case "func_train":
                    return new Train(entity, Around, corners);
                case "func_rotating":
                    return new Wheel(entity, Around);
                case "func_wall":
                    return new Wall(entity);
                case "func_areaportal":
                    return new Passage(entity, Around);
                default:
                    return null;
            }
        }

        private Door JoinTeam(Door door)
        {
            string name = Wording.TextOf(door.Entity, TEAM);
            if (name.Length == 0 || !teams.TryGetValue(name, out Team team))
            {
                team = new Team(Around);
                if (name.Length > 0)
                {
                    teams.Add(name, team);
                }
            }

            team.Add(door);
            return door;
        }
    }
}
