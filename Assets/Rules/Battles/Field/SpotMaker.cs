using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Battles
{
    /// <summary>Brings a spot of a layout into the level, down onto what is beneath it.</summary>
    internal static class SpotMaker
    {
        // The layout has a spot a little above the floor or in it. It is lifted out first, and falls from there.
        private const float LIFT = 32f;
        private const float DEEPEST_FALL = 96f;

        // From its place to each side of its box.
        private const float HALF_BOX = 16f;

        // What holds the player.
        private const Matter GROUND = Matter.Solid | Matter.Window | Matter.PlayerFence;

        public static Spot Make(Level level, Block block)
        {
            Entity entity = level.Add(block.Words);
            entity.Lowest = new Vector3(-HALF_BOX);
            entity.Highest = new Vector3(HALF_BOX);
            entity.Stops = Stops.Nothing;
            entity.PutAt(FindGround(level.Space, block.Place), new Vector3(0f, block.Angles.Y, 0f));
            return new Spot(block, entity);
        }

        // It stays where it was lifted to when it finds no ground, and when somebody or something is there already.
        private static Vector3 FindGround(ISpace space, Vector3 place)
        {
            Vector3 lifted = place + Vector3.UnitZ * LIFT;
            Meeting fall = space.Move(
                lifted, lifted - Vector3.UnitZ * DEEPEST_FALL, Vector3.Zero, Vector3.Zero,
                new Obstacles(GROUND, GROUND | Matter.Somebody));
            bool isOnGround = fall.IsStopped && !fall.StaysInside && fall.BeginsIn == null;
            return isOnGround ? fall.Place : lifted;
        }
    }
}
