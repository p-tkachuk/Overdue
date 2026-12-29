using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tools.Flying
{
    /// <summary>Where a flight through a map begins.</summary>
    internal static class FlightStart
    {
        /// <summary>A thing's place is in its middle, and the eyes are higher.</summary>
        public const float EYES_ABOVE_PLACE = 24f;

        private const string PLAYER_START = "info_player_start";

        /// <summary>The place where the player begins; the middle of the map when it has none.</summary>
        public static Flight Of(IMap map)
        {
            IReadOnlyDictionary<string, string> start = FindStart(map);
            float[] place = Numbers(Word(start, "origin"));
            if (place.Length != 3)
            {
                Body world = map.Bodies[0];
                return new Flight((world.Lowest + world.Highest) / 2f, 0f);
            }

            return new Flight(
                new Vector3(place[0], place[1], place[2] + EYES_ABOVE_PLACE),
                Numbers(Word(start, "angle")).FirstOrDefault());
        }

        /// <summary>
        /// Where the leader has come in, which an exit can choose; that of the map when he found no start there.
        /// </summary>
        public static Flight Of(Level level) => level.Leader == null || FindStart(level.Map) == null
            ? Of(level.Map)
            : new Flight(level.Leader.Place + new Vector3(0f, 0f, EYES_ABOVE_PLACE), level.Leader.Angles.Y);

        // Null when it has none.
        private static IReadOnlyDictionary<string, string> FindStart(IMap map) => map.Things.FirstOrDefault(
            thing => string.Equals(Word(thing, "classname"), PLAYER_START, StringComparison.OrdinalIgnoreCase));

        private static string Word(IReadOnlyDictionary<string, string> thing, string key) =>
            thing != null && thing.TryGetValue(key, out string word) ? word : string.Empty;

        private static float[] Numbers(string text)
        {
            var numbers = new List<float>();
            foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
                {
                    numbers.Add(number);
                }
            }

            return numbers.ToArray();
        }
    }
}
