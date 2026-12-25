using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>A way that was found through a net: places on the floor, one after the other.</summary>
    internal sealed class Way
    {
        // Who is farther than this from where he was on it last has been taken away from it. A push, or what he stands
        // on, does not take him so far.
        private const float FAR = 32f;

        private readonly IReadOnlyList<Vector3> places;
        private int at;

        public Way(IReadOnlyList<Vector3> places)
        {
            this.places = places;
        }

        /// <summary>Where he was last who goes on it.</summary>
        public Vector3 LeftAt { get; set; }

        /// <summary>Whether he has come to the last of the places.</summary>
        public bool IsOver => at >= places.Count;

        /// <summary>The place to which he goes now.</summary>
        public Vector3 Next => places[at];

        /// <summary>Whether somebody who stands at a place can still go on along it.</summary>
        public bool IsNear(Vector3 place) => Vector3.Distance(place, LeftAt) <= FAR;

        /// <summary>He has come to the next place.</summary>
        public void Reach() => at++;
    }
}
