using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Puts somebody to his corner who does not get on.</summary>
    internal sealed class Rescue
    {
        // How far below the corner he is set down at most, and how far beside it when it is taken.
        private const float DEEPEST = 64f;
        private const float APART = 8f;
        private const int CIRCLES = 4;
        private const int DIRECTIONS = 8;
        private const float FULL_TURN = 360f;

        // Of two places the one that is lower by less than this is not lower.
        private const float SAME = 0.01f;

        private readonly Footing footing;

        public Rescue(Footing footing)
        {
            this.footing = footing;
        }

        /// <summary>Whether he has been put there; otherwise he is where he was.</summary>
        public bool TryPutAt(Entity who, Vector3 corner)
        {
            Obstacles obstacles = Barriers.For(who);
            if (!footing.TrySetDown(who, corner, DEEPEST, obstacles, out Vector3 best)
                && !TryBeside(who, corner, obstacles, out best))
            {
                return false;
            }

            who.PutAt(best, who.Angles);
            return true;
        }

        // The lowest place around it, and of several as low the nearest.
        private bool TryBeside(Entity who, Vector3 corner, in Obstacles obstacles, out Vector3 best)
        {
            best = corner;
            for (int circle = 1; circle <= CIRCLES; circle++)
            {
                for (int index = 0; index < DIRECTIONS; index++)
                {
                    Vector2 way = Yaws.DirectionOf(index * FULL_TURN / DIRECTIONS) * (circle * APART);
                    if (footing.TrySetDown(who, corner + new Vector3(way, 0f), DEEPEST, obstacles, out Vector3 ground)
                        && ground.Z < best.Z - SAME)
                    {
                        best = ground;
                    }
                }
            }

            return best != corner;
        }
    }
}
