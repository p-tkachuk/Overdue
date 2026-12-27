using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Battles
{
    /// <summary>Finds the ground on which somebody comes to stand.</summary>
    internal sealed class BodyGround
    {
        // He is lifted a little first, as the place can lie in the floor.
        private const float LIFT = 32f;
        private const float DEEPEST_FALL = 96f;

        private const Matter GROUND = Matter.Solid | Matter.Window | Matter.PlayerFence;

        private readonly Level level;

        public BodyGround(Level level) => this.level = level;

        /// <summary>
        /// Where somebody lands who is let down at a place, as all others stand now. Without ground to land on, or
        /// room to fall, it is a little above that place. He is not moved.
        /// </summary>
        public Vector3 Under(Entity body, Vector3 place)
        {
            Vector3 from = place + Vector3.UnitZ * LIFT;
            Meeting fall = level.Space.Move(
                from, from - Vector3.UnitZ * DEEPEST_FALL, body.Lowest, body.Highest,
                new Obstacles(GROUND, GROUND | Matter.Somebody, body));
            return fall.IsStopped && !fall.StaysInside && fall.BeginsIn == null ? fall.Place : from;
        }
    }
}
