using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Maps;

namespace Overdue.Levels
{
    /// <summary>
    /// What is in a level. Kept by the part Levels, one for the program; asked by Play as a level is entered, and by
    /// dialogs, scenes and orders that bring somebody in while it runs.
    /// </summary>
    public interface ILevels
    {
        /// <summary>
        /// The level of a map as it stands when somebody enters it, with its <see cref="Level.Space"/>, and before
        /// anything runs in it. It is new each time. May be asked from any thread, also for two levels at once.
        /// </summary>
        Level Enter(IMap map, Arrival arrival);

        /// <summary>
        /// Brings somebody or something into a level that runs, with the next number. It is asked from the thread that
        /// the level runs on.
        /// </summary>
        /// <param name="words">
        /// What a map would write about it, by keys in any case, such as "classname", "targetname" or "newscaling". Its
        /// place and its angles are not read from them.
        /// </param>
        /// <param name="ground">
        /// The space of this level, to put it on the ground there; null to leave it where it is made.
        /// </param>
        /// <returns>Null when nothing can be made of its class.</returns>
        Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles,
            ISpace ground = null);
    }
}
