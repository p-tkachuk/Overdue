using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>
    /// How a move went: how far it got, what stopped it, and what it began in. What it began in does not stop it;
    /// whether that counts as being stopped is for who asks to say.
    /// </summary>
    public readonly struct Meeting
    {
        public Meeting(
            float share, Vector3 place, Vector3 normal, float distance, Entity entity, Matter matter, string picture,
            bool beginsInMap, Entity beginsIn, bool staysInside)
        {
            Share = share;
            Place = place;
            Normal = normal;
            Distance = distance;
            Entity = entity;
            Matter = matter;
            Picture = picture;
            BeginsInMap = beginsInMap;
            BeginsIn = beginsIn;
            StaysInside = staysInside;
        }

        /// <summary>How much of the way it went, from 0 to 1.</summary>
        public float Share { get; }

        /// <summary>
        /// Where it ended: a little before what stopped it, and at the end of the way if nothing did.
        /// </summary>
        public Vector3 Place { get; }

        public bool IsStopped => Share < 1f;

        /// <summary>
        /// The way the side faces that stopped it, of length 1, as it stands in the level. Nothing if nothing stopped
        /// it, and so are the next four.
        /// </summary>
        public Vector3 Normal { get; }

        /// <summary>Where that side lies: dot(Normal, place) of all places on it.</summary>
        public float Distance { get; }

        /// <summary>The entity that stopped it; null if it was the map itself.</summary>
        public Entity Entity { get; }

        /// <summary>What the solid is that stopped it: all that the map says of it.</summary>
        public Matter Matter { get; }

        /// <summary>The name of the picture on that side; null if it has none, as no box has.</summary>
        public string Picture { get; }

        /// <summary>Whether it began in the map's own solids.</summary>
        public bool BeginsInMap { get; }

        /// <summary>
        /// The entity it began in; the one with the lowest number if there are more, and null for none.
        /// </summary>
        public Entity BeginsIn { get; }

        /// <summary>
        /// Whether it never got out of something it began in: that still holds it at the end of the way.
        /// </summary>
        public bool StaysInside { get; }

        public bool BeginsInside => BeginsInMap || BeginsIn != null;
    }
}
