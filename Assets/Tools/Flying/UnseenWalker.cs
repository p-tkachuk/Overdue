using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Tools.Flying
{
    /// <summary>
    /// Keeps the party out of a level that is only looked at. While it is flown through nobody of them is there, so
    /// nobody is met and no zone is touched. Who walks there is one whom no picture shows.
    /// </summary>
    internal static class UnseenWalker
    {
        private const string CLASS = "classname";

        /// <summary>To be asked when the leader has come into a level, before anything runs in it.</summary>
        /// <param name="isWalking">Whether the player walks there, and does not fly.</param>
        public static void Enter(Level level, bool isWalking)
        {
            if (level.Leader == null)
            {
                return;
            }

            if (isWalking)
            {
                level.Leader.Look.IsHidden = true;
            }
            else
            {
                level.Remove(level.Leader);
            }
        }

        /// <summary>Lets somebody walk from where a flight has come to. Without room nobody is there.</summary>
        /// <param name="name">His class.</param>
        /// <returns>Whether he can walk there.</returns>
        public static bool Land(Level level, ILevels levels, string name, Flight flight)
        {
            var words = new Dictionary<string, string> { [CLASS] = name };
            level.Leader = levels.Make(level, words, Landing.PlaceUnder(flight), Vector3.Zero);
            if (level.Leader == null)
            {
                return false;
            }

            level.Leader.Stops = Stops.Box;
            bool hasLanded = Landing.Land(level, flight);
            Enter(level, hasLanded);
            return hasLanded;
        }
    }
}
