using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>Finds out who and what of a level is seen in a photograph.</summary>
    internal static class PhotographedOnes
    {
        // So many points of somebody have to be seen.
        private const int ENOUGH = 2;

        private const Matter OPAQUE = Matter.Solid | Matter.Window;

        // The words by which dialogs ask for somebody.
        private const string CLASS_NAME = "classname";
        private const string TARGET_NAME = "targetname";
        private const string SEQUENCE = "sequence";

        // The points of a box, each as shares of its three sides: the middle, and one near each corner.
        private const float MIDDLE = 0.5f;
        private const float NEAR_LOWEST = 1f / 20f;
        private const float NEAR_HIGHEST = 1f - NEAR_LOWEST;

        private static readonly Vector3[] POINTS =
        {
            new Vector3(MIDDLE, MIDDLE, MIDDLE),
            new Vector3(NEAR_LOWEST, NEAR_LOWEST, NEAR_LOWEST),
            new Vector3(NEAR_LOWEST, NEAR_LOWEST, NEAR_HIGHEST),
            new Vector3(NEAR_LOWEST, NEAR_HIGHEST, NEAR_LOWEST),
            new Vector3(NEAR_LOWEST, NEAR_HIGHEST, NEAR_HIGHEST),
            new Vector3(NEAR_HIGHEST, NEAR_LOWEST, NEAR_LOWEST),
            new Vector3(NEAR_HIGHEST, NEAR_LOWEST, NEAR_HIGHEST),
            new Vector3(NEAR_HIGHEST, NEAR_HIGHEST, NEAR_LOWEST),
            new Vector3(NEAR_HIGHEST, NEAR_HIGHEST, NEAR_HIGHEST),
        };

        /// <summary>All who are seen from an eye, as the level stands now, in the order of their numbers.</summary>
        public static IReadOnlyList<Photographed> In(Level level, in Eye eye)
        {
            var bounds = new PictureBounds(eye);
            // The leader holds the camera, so he hides nobody.
            var obstacles = new Obstacles(OPAQUE, OPAQUE | Matter.Somebody, level.Leader);
            var seen = new List<Photographed>();
            foreach (Entity entity in level.Entities)
            {
                if (HasLook(entity) && IsSeen(entity, level.Space, eye.Place, bounds, obstacles))
                {
                    seen.Add(new Photographed(
                        entity.WordOrNull(CLASS_NAME), entity.WordOrNull(TARGET_NAME), entity.WordOrNull(SEQUENCE)));
                }
            }

            return seen;
        }

        private static bool HasLook(Entity entity) =>
            (entity.Look.Model != null || entity.Look.Body != 0) && !entity.Look.IsHidden;

        private static bool IsSeen(
            Entity entity, ISpace space, Vector3 eye, in PictureBounds bounds, in Obstacles obstacles)
        {
            Vector3 lowest = entity.Place + entity.Lowest;
            Vector3 size = entity.Highest - entity.Lowest;
            int count = 0;
            foreach (Vector3 shares in POINTS)
            {
                Vector3 point = lowest + size * shares;
                // Most of a level is not in the picture, and that is found out much faster than what is in the way.
                if (bounds.Has(point) && IsMet(entity, space, eye, point, obstacles))
                {
                    count++;
                    if (count == ENOUGH)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The point is within the box, so a line that comes so far runs into it, if one can run into it at all.
        private static bool IsMet(Entity entity, ISpace space, Vector3 eye, Vector3 point, in Obstacles obstacles)
        {
            Meeting meeting = space.Move(eye, point, Vector3.Zero, Vector3.Zero, obstacles);
            return meeting.IsStopped && meeting.Entity == entity;
        }
    }
}
