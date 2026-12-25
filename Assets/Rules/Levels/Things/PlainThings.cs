using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Levels
{
    /// <summary>
    /// What is neither in the game's table nor a body of the map: places on a way, sparks, zones of lifts, and all that
    /// is only a place, such as a light.
    /// </summary>
    internal static class PlainThings
    {
        // How far their boxes reach to all sides.
        private const float REACH_OF_CORNER = 8f;
        private const float REACH_OF_SPARKS = 256f;

        /// <param name="entity">One that is as it was made: it stops nothing, has no box, and is not hidden.</param>
        /// <param name="name">Its class.</param>
        public static void Give(Entity entity, string name)
        {
            IReadOnlyDictionary<string, string> words = entity.Words;
            switch (name)
            {
                case MapClasses.CORNER:
                    SetBox(entity, REACH_OF_CORNER);
                    entity.Stops = Stops.Zone;
                    entity.Look.IsHidden = true;
                    break;
                case MapClasses.GRID:
                    entity.Lowest = words.ReadVector(MapKeys.LOWEST);
                    entity.Highest = words.ReadVector(MapKeys.HIGHEST);
                    entity.Look.IsHidden = true;
                    break;
                case MapClasses.SPARKS:
                    SetBox(entity, REACH_OF_SPARKS);
                    entity.Look.IsHidden = words.ReadNumber(MapKeys.SPARKS_ARE_OFF) != 0;
                    break;
                case MapClasses.LIFT_ZONE:
                    entity.Stops = Stops.Zone;
                    break;
            }
        }

        private static void SetBox(Entity entity, float reach)
        {
            entity.Lowest = new Vector3(-reach);
            entity.Highest = new Vector3(reach);
        }
    }
}
