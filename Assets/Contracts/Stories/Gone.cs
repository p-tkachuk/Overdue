using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Stories
{
    /// <summary>
    /// What does not come back when its map is entered again: what somebody took, and whom the party has beaten. Held
    /// by the story; written by the parts Skills, Orders, Battles and Saves, read by Levels.
    /// </summary>
    public sealed class Gone
    {
        private const uint STEP = 31;

        /// <summary>In the order in which it went.</summary>
        public IList<GoneThings> All { get; } = new List<GoneThings>();

        /// <summary>
        /// The number that stands for a map here, as saves have no name for it. It is made from the letters of the name
        /// but for the last one: maps whose names differ only in that have the same number, and what is gone in one of
        /// them is gone in the other. A capital letter is another letter than the small one: a map that is entered under
        /// two spellings has two numbers, and under each of them what went under the other is back.
        /// </summary>
        /// <param name="mapName">As it was written by whoever led into the map.</param>
        public static uint NumberOf(string mapName)
        {
            uint number = 0;
            for (int index = 0; index < mapName.Length - 1; index++)
            {
                number = unchecked((number + mapName[index]) * STEP);
            }

            return number;
        }

        /// <summary>What is gone from a map under one spelling of its name is gone from it under another.</summary>
        /// <param name="to">Nothing stays under the spelling before.</param>
        public void Respell(string mapName, string to)
        {
            uint before = NumberOf(mapName);
            uint after = NumberOf(to);
            for (int index = 0; before != after && index < All.Count; index++)
            {
                GoneThings one = All[index];
                if (one.Map == before)
                {
                    All[index] = one.Key == null
                        ? new GoneThings(after, one.Place) : new GoneThings(after, one.Key, one.Value);
                }
            }
        }
    }

    /// <summary>What is gone from a map: what stood at a place, or all that have a word in common.</summary>
    public sealed class GoneThings
    {
        /// <param name="place">Where the map puts it. It may be rounded to whole units, as in a save.</param>
        public GoneThings(uint map, Vector3 place)
        {
            Map = map;
            Place = place;
        }

        /// <param name="key">What the map calls the word, such as "battlegroupname".</param>
        public GoneThings(uint map, string key, string value)
        {
            Map = map;
            Key = key;
            Value = value;
        }

        /// <summary>The map's number, by <see cref="Gone.NumberOf"/>.</summary>
        public uint Map { get; }

        /// <summary>Null when it goes by the place.</summary>
        public string Key { get; }

        /// <summary>Null when it goes by the place.</summary>
        public string Value { get; }

        /// <summary>Nothing when it goes by a word.</summary>
        public Vector3 Place { get; }
    }
}
