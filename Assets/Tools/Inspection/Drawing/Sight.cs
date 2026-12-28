using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tools.Inspection
{
    /// <summary>
    /// Says whether something solid is between the eye and a place. What cannot be seen, such as a solid without any
    /// picture, hides nothing.
    /// </summary>
    internal sealed class Sight
    {
        // How far in front of something solid a place may lie and still be in sight, in map units: things are set into
        // walls and floors by a little.
        private const float SLACK = 2f;

        // How far it goes on inside something that cannot be seen, and through how many of them it looks.
        private const float STEP = 1f;
        private const int MOST_UNSEEN = 32;

        private readonly Level level;
        private readonly Func<string, bool> isInvisible;
        private readonly Obstacles obstacles =
            new Obstacles(Matter.Solid, Matter.Solid, null, entity => entity.Look.IsHidden);

        /// <param name="isInvisible">Whether nothing is seen of a picture, by its name.</param>
        public Sight(Level level, Func<string, bool> isInvisible)
        {
            this.level = level;
            this.isInvisible = isInvisible;
        }

        public Vector3 Eye { get; set; }

        public bool IsOutOfSight(Vector3 place)
        {
            Vector3 way = place - Eye;
            float length = way.Length();
            if (length <= SLACK)
            {
                return false;
            }

            way /= length;
            float done = 0f;
            for (int passed = 0; passed < MOST_UNSEEN && done < length - SLACK; passed++)
            {
                Meeting meeting = level.Space.Move(
                    Eye + way * done, Eye + way * (length - SLACK), Vector3.Zero, Vector3.Zero, obstacles);
                if (!meeting.IsStopped)
                {
                    return false;
                }

                if (meeting.Picture == null || !isInvisible(meeting.Picture))
                {
                    return true;
                }

                // What a line begins in does not stop it.
                done = Math.Max(Vector3.Dot(meeting.Place - Eye, way), done) + STEP;
            }

            return false;
        }
    }
}
