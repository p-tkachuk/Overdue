using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Stories;

namespace Overdue.Levels
{
    /// <summary>What does not come back in one map.</summary>
    internal sealed class GoneFromMap
    {
        // A thing is the one that is gone when it is written nearer to the place than this. Saves round the places.
        private const float NEAR = 1f;

        private readonly Vector3[] places;

        // By each key the values that are gone. Nearly all lines have the same key.
        private readonly Dictionary<string, HashSet<string>> valuesOf =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        /// <param name="gone">That of the story; null for nothing.</param>
        public GoneFromMap(Gone gone, string mapName)
        {
            uint map = Gone.NumberOf(mapName);
            IEnumerable<GoneThings> all = gone?.All ?? Enumerable.Empty<GoneThings>();
            GoneThings[] here = all.Where(things => things.Map == map).ToArray();
            places = here.Where(things => things.Key == null).Select(things => things.Place).ToArray();
            foreach (GoneThings things in here.Where(things => things.Key != null))
            {
                if (!valuesOf.TryGetValue(things.Key, out HashSet<string> values))
                {
                    values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    valuesOf.Add(things.Key, values);
                }

                values.Add(things.Value);
            }
        }

        /// <param name="thing">What the map writes about it.</param>
        public bool Has(IReadOnlyDictionary<string, string> thing) => HasPlaceOf(thing) || HasWordOf(thing);

        // A thing for which the map writes no place cannot be gone by one.
        private bool HasPlaceOf(IReadOnlyDictionary<string, string> thing)
        {
            if (places.Length == 0 || !thing.Has(MapKeys.PLACE))
            {
                return false;
            }

            Vector3 place = thing.ReadVector(MapKeys.PLACE);
            foreach (Vector3 gone in places)
            {
                // Nearly all are too far away along X already, and that is quick to tell.
                if (Math.Abs(gone.X - place.X) < NEAR && Vector3.Distance(gone, place) < NEAR)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasWordOf(IReadOnlyDictionary<string, string> thing)
        {
            foreach (KeyValuePair<string, HashSet<string>> gone in valuesOf)
            {
                string value = thing.Read(gone.Key);
                if (value != null && gone.Value.Contains(value))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
