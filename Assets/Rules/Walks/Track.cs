using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>The way that somebody has come who is followed: places, one after the other.</summary>
    internal sealed class Track
    {
        /// <summary>How far each place is from the one before, at least.</summary>
        public const float APART = 16f;

        /// <summary>So many places are kept.</summary>
        public const int LENGTH = 30;

        // The last one is where he was last.
        private readonly List<Vector3> places;

        /// <param name="places">The oldest first.</param>
        public Track(IEnumerable<Vector3> places)
        {
            this.places = places.ToList();
        }

        /// <summary>Who has gone on it. Some may follow somebody else by now.</summary>
        public HashSet<Entity> Followers { get; } = new HashSet<Entity>();

        /// <summary>The same way for somebody else, whom nobody follows on it yet.</summary>
        public Track Copy() => new Track(places);

        /// <summary>Takes in where he is now.</summary>
        public void Note(Vector3 place)
        {
            if (places.Count > 0 && !(Vector3.Distance(places[places.Count - 1], place) >= APART))
            {
                return;
            }

            places.Add(place);
            if (places.Count > LENGTH)
            {
                places.RemoveAt(0);
            }
        }

        /// <summary>The place that is so far back along it from where he stands; its end when it is shorter.</summary>
        public Vector3 Back(Vector3 place, float distance)
        {
            float left = Math.Max(distance, 0f);
            for (int index = places.Count - 1; index >= 0; index--)
            {
                float length = Vector3.Distance(place, places[index]);
                if (length > 0f && length >= left)
                {
                    return Vector3.Lerp(place, places[index], left / length);
                }

                left -= length;
                place = places[index];
            }

            return place;
        }
    }
}
