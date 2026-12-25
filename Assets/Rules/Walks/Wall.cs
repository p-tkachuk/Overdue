using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>A wall that lies between somebody and his goal.</summary>
    internal readonly struct Wall
    {
        public Wall(Vector2 away, float distance, Vector2? opening)
        {
            Away = away;
            Distance = distance;
            Opening = opening;
        }

        /// <summary>The way that its face looks, over the ground and of length 1.</summary>
        public Vector2 Away { get; }

        /// <summary>How far he can go towards his goal until his box meets it.</summary>
        public float Distance { get; }

        /// <summary>
        /// The way along it to where it ends within the width of his box, as beside a doorway; null when it does not.
        /// </summary>
        public Vector2? Opening { get; }
    }
}
