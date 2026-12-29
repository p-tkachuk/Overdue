using System;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Walks
{
    /// <summary>What is in the way of who walks, and what he heeds of it.</summary>
    internal static class Barriers
    {
        private const string DOOR = "func_door";
        private const string WALL = "func_wall";
        private const string FOR_SKILL = "wsequence";

        // The entry of the dialogs that doors have which open for everybody.
        private const string FOR_ALL = "9999:9999";

        private const Matter FENCES = Matter.PlayerFence | Matter.CharacterFence;
        private const Matter ALL = Matter.Solid | Matter.Window | FENCES;

        private static readonly Predicate<Entity> CAN_MOVE = entity => !WalkWords.IsA(entity, WALL);
        private static readonly Predicate<Entity> OPENS_FOR_ALL = IsDoorForAll;

        /// <summary>What is in the way of a net: nobody, and no door that opens for whoever walks into it.</summary>
        public static readonly Obstacles FOR_NETS = new Obstacles(ALL, ALL, null, OPENS_FOR_ALL);

        /// <summary>All that stops his step.</summary>
        public static Obstacles For(Entity who) => Without(who, Matter.None);

        /// <summary>The same when he is pushed: then no fence for characters holds him.</summary>
        public static Obstacles ForPushed(Entity who) => Without(who, Matter.CharacterFence);

        /// <summary>What stops one who goes through everybody.</summary>
        public static Obstacles ForStraight(Entity who)
        {
            Matter matter = MatterFor(who);
            return new Obstacles(matter, matter, who);
        }

        /// <summary>The same on a way through a net, where both fences are in the way of everybody.</summary>
        public static Obstacles ForWay(Entity who) => new Obstacles(ALL, ALL, who);

        /// <summary>What he feels as a wall: of all that stops him only what never moves.</summary>
        public static Obstacles WallsFor(Entity who)
        {
            Matter matter = MatterFor(who);
            return new Obstacles(matter, matter, who, CAN_MOVE);
        }

        /// <summary>Everybody else.</summary>
        public static Obstacles OthersThan(Entity who) => new Obstacles(Matter.None, Matter.Somebody, who);

        /// <summary>Whether what he has met never moves: the level itself, or a wall that is an entity.</summary>
        public static bool IsStill(in Meeting meeting) => meeting.Entity == null || !CAN_MOVE(meeting.Entity);

        public static bool IsDoor(Entity entity) => WalkWords.IsA(entity, DOOR);

        /// <summary>Whether it is a door that opens for whoever walks into it.</summary>
        public static bool IsDoorForAll(Entity entity) =>
            IsDoor(entity) && WalkWords.Text(entity, WalkWords.SEQUENCE) == FOR_ALL
            && WalkWords.Text(entity, FOR_SKILL).Length == 0;

        /// <summary>Whether it is a door that stands open. To use it does not get it out of the way.</summary>
        /// <param name="entity">Null for none.</param>
        public static bool IsOpenDoor(Entity entity) =>
            entity?.Mover != null && entity.Mover.Stage == Stage.Away && IsDoor(entity);

        private static Obstacles Without(Entity who, Matter none)
        {
            Matter matter = MatterFor(who) & ~none;
            bool passesOthers = who.Walk != null && who.Walk.PassesOthers;
            return new Obstacles(matter, passesOthers ? matter : matter | Matter.Somebody, who);
        }

        private static Matter MatterFor(Entity who) =>
            who.Walk != null && who.Walk.PassesFences ? ALL & ~FENCES : ALL;
    }
}
