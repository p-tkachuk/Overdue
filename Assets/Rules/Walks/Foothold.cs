using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>What came of looking for a place to stand: the place, or what keeps him from it.</summary>
    internal readonly struct Foothold
    {
        /// <summary>There is no place to stand.</summary>
        public static readonly Foothold NONE = default;

        private Foothold(bool isThere, Vector3 place, Entity door)
        {
            IsThere = isThere;
            Place = place;
            Door = door;
        }

        public bool IsThere { get; }

        /// <summary>Where he stands then.</summary>
        public Vector3 Place { get; }

        /// <summary>The door that is in the way; null when it is something else.</summary>
        public Entity Door { get; }

        public static Foothold At(Vector3 place) => new Foothold(true, place, null);

        public static Foothold Behind(Entity door) => new Foothold(false, default, door);
    }
}
