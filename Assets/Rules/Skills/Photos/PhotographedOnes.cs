using System;
using System.Collections.Generic;
using System.Linq;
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

        // Whoever is seen between two walls can have all corners behind them. So who looks closer counts these too: rows
        // of so many points across somebody, as he is seen, and as many rows from his feet to his head. The points of a
        // single row are not enough, whichever way it goes. It is about the same share as that of the others.
        private const int ROWS = 5;
        private const int ENOUGH_OF_ROWS = 6;

        /// <summary>All who are seen from an eye, as the level stands now, in the order of their numbers.</summary>
        /// <param name="looksCloser">Whether somebody is found too who is seen only through a gap.</param>
        public static IReadOnlyList<Photographed> In(Level level, in Eye eye, bool looksCloser)
        {
            var bounds = new PictureBounds(eye);
            // The leader holds the camera, so he hides nobody.
            var obstacles = new Obstacles(OPAQUE, OPAQUE | Matter.Somebody, level.Leader);
            var seen = new List<Photographed>();
            foreach (Entity entity in level.Entities)
            {
                if (HasLook(entity) && IsSeen(entity, level.Space, eye.Place, bounds, obstacles, looksCloser))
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
            Entity entity, ISpace space, Vector3 eye, in PictureBounds bounds, in Obstacles obstacles,
            bool looksCloser) =>
            AreSeen(PointsOf(entity), ENOUGH, entity, space, eye, bounds, obstacles)
            || (looksCloser && AreSeen(RowsOf(entity, eye), ENOUGH_OF_ROWS, entity, space, eye, bounds, obstacles));

        private static IEnumerable<Vector3> PointsOf(Entity entity)
        {
            Vector3 lowest = entity.Place + entity.Lowest;
            Vector3 size = entity.Highest - entity.Lowest;
            return POINTS.Select(shares => lowest + size * shares);
        }

        // They stand upright in the middle of the box, and go from one side of it to the other as the eye sees it.
        private static IEnumerable<Vector3> RowsOf(Entity entity, Vector3 eye)
        {
            Vector3 middle = entity.Place + (entity.Lowest + entity.Highest) / 2f;
            Vector3 half = (entity.Highest - entity.Lowest) / 2f;
            Vector3 across = Across(middle - eye, half);
            for (int row = 0; row < ROWS; row++)
            {
                for (int column = 0; column < ROWS; column++)
                {
                    yield return middle + across * Share(column) + Vector3.UnitZ * (half.Z * Share(row));
                }
            }
        }

        // From the middle of a box to its side, on level and square to the way that one looks at it.
        private static Vector3 Across(Vector3 way, Vector3 half)
        {
            var across = new Vector3(way.Y, -way.X, 0f);
            float reach = MathF.Max(MathF.Abs(across.X) / half.X, MathF.Abs(across.Y) / half.Y);

            // Who looks straight down, or at a box without a size, has no such way.
            return reach > 0f && float.IsFinite(reach) ? across / reach : new Vector3(half.X, 0f, 0f);
        }

        // Where a row is between the middle of the box, 0, and its two sides, -1 and 1.
        private static float Share(int row) => (2f * row + 1f) / ROWS - 1f;

        private static bool AreSeen(
            IEnumerable<Vector3> points, int enough, Entity entity, ISpace space, Vector3 eye, in PictureBounds bounds,
            in Obstacles obstacles)
        {
            int count = 0;
            foreach (Vector3 point in points)
            {
                // Most of a level is not in the picture, and that is found out much faster than what is in the way.
                if (bounds.Has(point) && IsMet(entity, space, eye, point, obstacles))
                {
                    count++;
                    if (count == enough)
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
