using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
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
            IReadOnlyDictionary<string, string> start = map.Things.FirstOrDefault(
                thing => string.Equals(Word(thing, "classname"), PLAYER_START, StringComparison.OrdinalIgnoreCase));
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
