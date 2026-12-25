using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>The box in the map that an entity takes, with some room around it.</summary>
    internal static class EntitySpace
    {
        public static void Write(Entity entity, Draft numbers)
        {
            Vector3 lowest = entity.Lowest;
            Vector3 highest = entity.Highest;
            if (entity.Stops == Stops.Body && entity.Angles != Vector3.Zero)
            {
                // However it is turned, no corner gets out of this.
                Vector3 most = Vector3.Max(Vector3.Abs(lowest), Vector3.Abs(highest));
                highest = new Vector3(Math.Max(most.X, Math.Max(most.Y, most.Z)));
                lowest = -highest;
            }

            numbers.Three(EntityPlaces.SPACE_LOWEST, entity.Place + lowest - Vector3.One);
            numbers.Three(EntityPlaces.SPACE_HIGHEST, entity.Place + highest + Vector3.One);
        }
    }
}
