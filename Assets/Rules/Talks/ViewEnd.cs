using System.Numerics;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>
    /// Who or what is at an end of the view: an entity, along with which the view goes, or a place in the level.
    /// Without either it is missing.
    /// </summary>
    internal readonly struct ViewEnd
    {
        private readonly bool isPlace;

        /// <param name="entity">Null for a missing end.</param>
        public ViewEnd(Entity entity)
        {
            Entity = entity;
            Place = Vector3.Zero;
            isPlace = false;
        }

        public ViewEnd(Vector3 place)
        {
            Entity = null;
            Place = place;
            isPlace = true;
        }

        public bool IsMissing => Entity == null && !isPlace;

        /// <summary>Null for a place, and when it is missing.</summary>
        public Entity Entity { get; }

        /// <summary>Only for an end that is a place.</summary>
        public Vector3 Place { get; }
    }
}
