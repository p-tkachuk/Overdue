using System.Numerics;
using Overdue.Levels;

namespace Overdue.Skills
{
    /// <summary>Finds where somebody has to stand to take a thing.</summary>
    internal static class ThingWay
    {
        // What a thing is called, and the word by which its corners name it.
        private const string NAME = "targetname";
        private const string CORNER_OF = "target";

        private const float REACH_OF_CORNER = 10f;
        private const float REACH_OF_THING = 32f;
        private const float HALF_CIRCLE = 180f;

        /// <summary>To the nearest corner of the thing, or without one to the thing itself.</summary>
        public static Errand Find(Level level, Entity taker, Entity thing)
        {
            Entity corner = FindCorner(level, taker, thing.Word(NAME));
            return corner == null
                ? new Errand
                {
                    Place = thing.Place, Reach = REACH_OF_THING, Yaw = thing.Angles.Y + HALF_CIRCLE,
                }
                : new Errand
                {
                    Place = corner.Place, Reach = REACH_OF_CORNER, IsExact = true, Yaw = corner.Angles.Y,
                };
        }

        private static Entity FindCorner(Level level, Entity taker, string name)
        {
            Entity nearest = null;
            float least = float.PositiveInfinity;
            foreach (Entity entity in level.Entities)
            {
                if (!entity.IsNamed(CORNER_OF, name))
                {
                    continue;
                }

                float distance = Vector3.DistanceSquared(entity.Place, taker.Place);
                if (distance < least)
                {
                    least = distance;
                    nearest = entity;
                }
            }

            return nearest;
        }
    }
}
