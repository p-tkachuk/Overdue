using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Battles
{
    /// <summary>Follows the line from one spot to who is on another.</summary>
    internal static class LineOfSight
    {
        // How high the line begins and ends over where somebody stands.
        private const float HEIGHT = 15f;

        private const Matter WALLS = Matter.Solid | Matter.Window;

        /// <summary>What <see cref="IField.IsClear"/> says of two spots that are not the same.</summary>
        public static bool IsClear(Battle battle, Spot from, Spot to, Fighter through)
        {
            Entity looking = battle.At(from)?.Body;
            Entity aimedAt = battle.At(to)?.Body;
            Vector3 start = Above(from.Place);
            if (aimedAt != null && IsInBox(start, aimedAt))
            {
                return true;
            }

            Meeting meeting = battle.Level.Space.Move(
                start, Above(aimedAt?.Place ?? to.Place), Vector3.Zero, Vector3.Zero,
                new Obstacles(WALLS, WALLS | Matter.Somebody, looking, LetThrough(through?.Body)));
            return !meeting.IsStopped || (aimedAt != null && meeting.Entity == aimedAt);
        }

        private static Vector3 Above(Vector3 place) => place + Vector3.UnitZ * HEIGHT;

        // Then the line has arrived before it begins.
        private static bool IsInBox(Vector3 place, Entity body)
        {
            Vector3 fromBody = place - body.Place;
            return body.Stops == Stops.Box && Vector3.Clamp(fromBody, body.Lowest, body.Highest) == fromBody;
        }

        private static Predicate<Entity> LetThrough(Entity body) =>
            body == null ? (Predicate<Entity>)null : entity => entity == body;
    }
}
