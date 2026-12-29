using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Puts somebody who does not get on to his corner, or to the place of his errand.</summary>
    internal sealed class Rescue
    {
        // How far below the corner he is set down at most, and how far beside it when it is taken.
        private const float DEEPEST = 64f;
        private const float APART = 8f;

        // When there is no such place either, he is set down under the corner from twice as high, also out of a ceiling.
        // The game has no such thing: who is stuck on his way to such a corner stays so for good.
        private const float DEEPEST_AT_LAST = 128f;

        // A place that is a little in the ground has it no farther above.
        private const float ABOVE = 18f;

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
                && !TryBeside(who, corner, obstacles, out best)
                && !footing.TryLetOut(who, corner, DEEPEST_AT_LAST, obstacles, out best))
            {
                return false;
            }

            who.PutAt(best, who.Angles);
            return true;
        }

        /// <summary>
        /// Puts him just at a place and on the ground under it, whoever stands there and whatever else is there.
        /// </summary>
        public void PutJustAt(Entity who, Vector3 place)
        {
            Obstacles obstacles = Barriers.ForStraight(who);
            if (!footing.TrySetDown(who, place, DEEPEST, obstacles, out Vector3 ground)
                && !footing.TrySetDown(who, place + Vector3.UnitZ * ABOVE, ABOVE, obstacles, out ground))
            {
                ground = footing.LetDown(who, place, DEEPEST, obstacles);
            }

            who.PutAt(ground, who.Angles);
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
