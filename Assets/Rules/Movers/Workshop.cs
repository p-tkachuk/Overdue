using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Makes what the class of each entity says, and puts those together that belong together.</summary>
    internal sealed class Workshop
    {
        /// <summary>The key of an entity's class.</summary>
        public const string CLASS = "classname";

        private const string TEAM = "team";

        private readonly Surroundings around;
        private readonly Dictionary<string, Team> teams = new Dictionary<string, Team>(StringComparer.Ordinal);

        // A lift comes just before its zone.
        private Lift lift;

        public Workshop(Surroundings around) => this.around = around;

        /// <summary>Makes all that a level has, in the order of their numbers.</summary>
        public IReadOnlyList<Thing> MakeAll()
        {
            var things = new List<Thing>();
            foreach (Entity entity in around.Level.Entities)
            {
                string name = Wording.TextOf(entity, CLASS);
                if (name == Corners.CLASS)
                {
                    around.Corners.Add(entity);
                }
                else if ((MakeBody(name, entity) ?? MakeOther(name, entity)) is Thing thing)
                {
                    things.Add(thing);
                    around.Roster.Add(thing);
                    around.Names.Add(thing);
                }
            }

            return things;
        }

        private Thing MakeBody(string name, Entity entity)
        {
            switch (name)
            {
                case "func_door":
                    return JoinTeam(new Door(entity, new SlidingWay(entity, around.Choices), around));
                case "func_door_rotating":
                    return JoinTeam(new Door(entity, new TurningWay(entity, around.Level), around));
                case "func_train":
                    return new Train(entity, around);
                case "func_rotating":
                    return new Wheel(entity, around);
                case "func_wall":
                    return new Wall(entity);
                case "func_button":
                    return new Button(entity, around);
                case "func_plat":
                    lift = new Lift(entity, around);
                    return lift;
                default:
                    return null;
            }
        }

        private Thing MakeOther(string name, Entity entity)
        {
            switch (name)
            {
                case "func_areaportal":
                    return new Passage(entity, around);
                case "trigger_multiple":
                    return new RestingZone(entity, around);
                case "trigger_once":
                    return new SingleZone(entity, around);
                case "trigger_console":
                    return new LineZone(entity, around);
                case "trigger_changelevel":
                    return new Exit(entity, around);
                case "trigger_push":
                    return new Stream(entity, around);
                case "trigger_relay":
                    return new Relay(entity, around);
                case "trigger_elevator":
                    return new Call(entity, around);
                case "lift_zone":
                    return lift == null ? null : new LiftZone(entity, lift, around);
                case "light":
                    return SwitchedLamp.CanBeSwitched(entity) ? new SwitchedLamp(entity, around) : null;
                case "target_speaker":
                    return new Speaker(entity, around);
                case "spew":
                    return new Sparks(entity);
                case WaitingUse.CLASS:
                    return new WaitingUse(entity, around);
                default:
                    return null;
            }
        }

        private Door JoinTeam(Door door)
        {
            string name = Wording.TextOf(door.Entity, TEAM);
            if (name.Length == 0 || !teams.TryGetValue(name, out Team team))
            {
                team = new Team(around);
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
