using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// The game's table of classes. May be asked from any thread. Kept by the part Levels, one for the program; asked
    /// by who makes a level, from a map or from a save, and by our lists of characters.
    /// </summary>
    public interface IKinds
    {
        /// <summary>All of them, in the order of the table.</summary>
        IReadOnlyList<EntityKind> All { get; }

        /// <summary>The kind of a class by its name in any case; null for one that is not in the table.</summary>
        EntityKind Find(string name);
    }
}
