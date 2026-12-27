using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Battles
{
    /// <summary>Brings a view that got into a wall to where the leader is seen from.</summary>
    internal static class ViewWall
    {
        // What the leader is seen from is so high over his place, where there is room. A cube looks for it from a lower
        // point on, so far from its middle to each side.
        private const float OVER_LEADER = 72f;
        private const float LOWEST_OVER_LEADER = 17f;
        private const float HALF_CUBE = 8f;

        // How far off what stopped them the cube and the line are put.
        private const float CUBE_OFF = 1.5f;
        private const float LINE_OFF = 1f;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.CharacterFence;

        /// <summary>The place itself, or one before the wall in which it is.</summary>
        public static Vector3 LeadOut(Level level, Vector3 place)
        {
            if (level.Leader == null || (level.Space.At(place) & Matter.Solid) == 0)
            {
                return place;
            }

            var obstacles = new Obstacles(WALLS, WALLS, level.Leader);
            Vector3 over = FindOverLeader(level, obstacles);
            Meeting line = level.Space.Move(over, place, Vector3.Zero, Vector3.Zero, obstacles);
            return line.IsStopped && !line.BeginsInside ? line.Place + line.Normal * LINE_OFF : place;
        }

        private static Vector3 FindOverLeader(Level level, in Obstacles obstacles)
        {
            Vector3 place = level.Leader.Place;
            Vector3 highest = place + Vector3.UnitZ * OVER_LEADER;
            var corner = new Vector3(HALF_CUBE);
            Meeting cube = level.Space.Move(
                place + Vector3.UnitZ * LOWEST_OVER_LEADER, highest, -corner, corner, obstacles);
            return cube.IsStopped && !cube.BeginsInside ? cube.Place + cube.Normal * CUBE_OFF : highest;
        }
    }
}
