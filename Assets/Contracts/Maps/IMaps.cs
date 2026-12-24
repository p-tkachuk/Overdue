using System.Collections.Generic;
using System.IO;

namespace Overdue.Maps
{
    /// <summary>
    /// The game's maps. May be asked from any thread. Kept by the part Maps; asked by Play as a level is entered, and by
    /// our lists of maps.
    /// </summary>
    public interface IMaps
    {
        /// <summary>The names of the maps there are, sorted, without folder and ending.</summary>
        IReadOnlyList<string> Names { get; }

        /// <summary>Reads a map, in any case of its name. It is new each time.</summary>
        /// <returns>Null when there is none of that name.</returns>
        /// <exception cref="InvalidDataException">Its file cannot be read.</exception>
        IMap Read(string name);
    }
}
