using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>How somebody turns who stands.</summary>
    internal static class Turns
    {
        // In degrees a tick.
        private const float FASTEST = 25f;

        /// <summary>Turns him by as much as he can in a tick, the shorter way round.</summary>
        /// <returns>Whether he faces that way now.</returns>
        public static bool Toward(Entity who, float yaw)
        {
            float to = Yaws.Within(yaw);
            if (who.Angles.Y != to)
            {
                Face(who, Yaws.Turn(who.Angles.Y, to, FASTEST));
            }

            return who.Angles.Y == to;
        }

        /// <summary>
        /// Has him face a place at once, in whole degrees. When it is right above or below him he stays as he is.
        /// </summary>
        public static void FaceAtOnce(Entity who, Vector3 place)
        {
            Vector2 direction = Yaws.Between(who.Place, place);
            if (direction != Vector2.Zero)
            {
                Face(who, Yaws.Of(direction));
            }
        }

        private static void Face(Entity who, float yaw) =>
            who.MoveTo(who.Place, new Vector3(who.Angles.X, yaw, who.Angles.Z));
    }
}
