using System.Collections.Generic;
using System.Numerics;
using Overdue.Maps;

namespace Overdue.Levels
{
    /// <summary>
    /// Makes a thing a body of its map, such as a door: its box, what it stops, and whether it is seen.
    /// </summary>
    internal static class BodyLook
    {
        private const char MARK = '*';

        // Flags of a wall.
        private const int IS_UNSEEN = 1;
        private const int IS_SEEN_ALL_THE_SAME = 4;
        private const int STOPS_NOBODY = 8;

        // A flag of a zone.
        private const int IS_OFF = 4;

        /// <summary>Whether a thing is a body of the map.</summary>
        /// <param name="body">Its index. The world's own is never one.</param>
        public static bool TryFind(IReadOnlyDictionary<string, string> words, IMap map, out int body)
        {
            string model = words.Read(MapKeys.MODEL);
            body = model != null && model[0] == MARK ? WordReading.ToWhole(model.Substring(1)) : 0;
            return body > 0 && body < map.Bodies.Count;
        }

        /// <param name="name">Its class.</param>
        public static void Give(Entity thing, string name, int body, IMap map)
        {
            thing.Look.Body = body;
            thing.Lowest = map.Bodies[body].Lowest - Vector3.One;
            thing.Highest = map.Bodies[body].Highest + Vector3.One;
            thing.Stops = StopsOf(name, thing.Words);
            thing.Look.IsHidden = IsHidden(name, thing.Words);
        }

        private static Stops StopsOf(string name, IReadOnlyDictionary<string, string> words) => name switch
        {
            MapClasses.FOG => Stops.Nothing,
            MapClasses.PARTICLES => Stops.Nothing,
            MapClasses.WALL => words.HasFlag(STOPS_NOBODY) ? Stops.Nothing : Stops.Body,
            MapClasses.ZONE => words.HasFlag(IS_OFF) ? Stops.Nothing : Stops.Zone,
            _ => MapClasses.IsZone(name) ? Stops.Zone : Stops.Body,
        };

        private static bool IsHidden(string name, IReadOnlyDictionary<string, string> words) => name switch
        {
            MapClasses.UNSEEN_BODY => true,
            MapClasses.WALL => words.HasFlag(IS_UNSEEN) && !words.HasFlag(IS_SEEN_ALL_THE_SAME),
            _ => MapClasses.IsZone(name),
        };
    }
}
