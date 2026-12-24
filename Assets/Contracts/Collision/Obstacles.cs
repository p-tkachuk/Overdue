using System;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>What stops a move. All else it passes through as if it were not there.</summary>
    public readonly struct Obstacles
    {
        /// <param name="ofMap">What stops it of the map itself. A solid with any of these stops it.</param>
        /// <param name="ofEntities">
        /// The same for the bodies of entities; with <see cref="Matter.Somebody"/> their boxes stop it too.
        /// </param>
        /// <param name="except">An entity that does not, such as the one that moves; null for none.</param>
        /// <param name="passes">
        /// Asked of each entity in the way whether it lets the move through; null for none.
        /// </param>
        public Obstacles(Matter ofMap, Matter ofEntities, Entity except = null, Predicate<Entity> passes = null)
        {
            OfMap = ofMap;
            OfEntities = ofEntities;
            Except = except;
            Passes = passes;
        }

        public Matter OfMap { get; }

        public Matter OfEntities { get; }

        public Entity Except { get; }

        public Predicate<Entity> Passes { get; }
    }
}
