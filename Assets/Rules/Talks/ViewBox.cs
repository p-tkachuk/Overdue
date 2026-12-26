using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Talks
{
    /// <summary>The box round the view, which keeps it off the walls, and all that can be in its way.</summary>
    internal sealed class ViewBox
    {
        // How far it reaches to every side.
        private const float REACH = 8f;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.CharacterFence;

        private readonly Level level;

        /// <param name="level">Its space is asked. Its leader is never in the way.</param>
        public ViewBox(Level level)
        {
            this.level = level;
        }

        /// <summary>
        /// Moves it from one place to another, as far as it gets. What it begins in does not stop it.
        /// </summary>
        /// <param name="isStoppedByPeople">Whether people and things can be in its way too.</param>
        public Meeting Move(Vector3 from, Vector3 to, bool isStoppedByPeople)
        {
            Matter ofEntities = isStoppedByPeople ? WALLS | Matter.Somebody : WALLS;
            var highest = new Vector3(REACH, REACH, REACH);
            return level.Space.Move(from, to, -highest, highest, new Obstacles(WALLS, ofEntities, level.Leader));
        }

        /// <summary>Whether it gets all the way.</summary>
        public bool Gets(Vector3 from, Vector3 to, bool isStoppedByPeople) =>
            !Move(from, to, isStoppedByPeople).IsStopped;
    }
}
