using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tools.Flying
{
    /// <summary>Puts the leader where a flight has come to, so that the player can walk from there.</summary>
    internal static class Landing
    {
        // So high a step he goes up. In many maps he begins with his feet that deep in the ground, and walks out of it.
        private const float STEP = 18f;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.PlayerFence;

        /// <summary>Whether there is a leader who has room at a place, at least from a step above his feet on.</summary>
        public static bool HasRoom(Level level, Vector3 place)
        {
            Entity leader = level.Leader;
            return leader != null && !level.Space.Move(
                place, place, leader.Lowest + new Vector3(0f, 0f, STEP), leader.Highest,
                new Obstacles(WALLS, WALLS | Matter.Somebody, leader)).BeginsInside;
        }

        /// <summary>The place of somebody whose eyes are where the flight's are.</summary>
        public static Vector3 PlaceUnder(Flight flight) =>
            flight.Place - new Vector3(0f, 0f, FlightStart.EYES_ABOVE_PLACE);

        /// <summary>
        /// Puts the leader there, with his eyes where the flight's are, and turned the same way. Without room he stays
        /// where he is.
        /// </summary>
        /// <returns>Whether he can walk where he is now.</returns>
        public static bool Land(Level level, Flight flight)
        {
            Vector3 place = PlaceUnder(flight);
            if (HasRoom(level, place))
            {
                level.Leader.PutAt(place, new Vector3(0f, flight.ToEye(0f).Angles.Y, 0f));
                return true;
            }

            return level.Leader != null && HasRoom(level, level.Leader.Place);
        }
    }
}
