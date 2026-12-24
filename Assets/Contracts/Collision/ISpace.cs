using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Collision
{
    /// <summary>
    /// The space of a level: what a line or a moving box meets in the map and among the entities, as they stand in the
    /// level's record when it is asked. Made by the part Collision; asked by all who move, look, listen or stand
    /// somewhere. It is asked from one thread at a time.
    /// </summary>
    public interface ISpace
    {
        /// <summary>
        /// Moves a box straight from one place to another, as far as it gets. It does not turn, and nothing is written
        /// into the level. When both places are the same it only says what the box is in.
        /// </summary>
        /// <param name="lowest">
        /// The lowest corner of the box around the place; for a line the same as the highest.
        /// </param>
        Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles);

        /// <summary>What a point is in: of all the map and of all entities together that have it in them.</summary>
        Matter At(Vector3 point);

        /// <summary>
        /// The entities of one kind whose box is touched by this box, in the order of their numbers. An entity's box is
        /// the one from its lowest to its highest corner around its place, whatever its angles are.
        /// </summary>
        /// <param name="lowest">The lowest corner of the box in the map.</param>
        /// <param name="found">Is emptied and filled.</param>
        void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found);
    }
}
