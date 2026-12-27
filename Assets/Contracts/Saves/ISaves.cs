using System.Collections.Generic;
using System.IO;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>
    /// The game's save files. Kept by the part Saves, one for the program; asked by Play for a game that goes on and for
    /// one that is saved, and by Menus for the list of saves.
    /// </summary>
    public interface ISaves
    {
        /// <summary>May be asked from any thread.</summary>
        /// <param name="file">The whole file. It is not changed, and not kept.</param>
        /// <exception cref="InvalidDataException">It is no save, or a broken one.</exception>
        ISave Read(byte[] file);

        /// <summary>
        /// The save of a story and of the level that the player stands in, as they are now. Neither is changed, but for
        /// what <see cref="Mystech.IDevices.AddInsides"/> does to the story, which nobody can tell. Asked from the
        /// thread that the level runs on.
        /// </summary>
        /// <param name="comment">See <see cref="ISave.Comment"/>. Of a long one only the beginning is kept.</param>
        /// <returns>The whole file.</returns>
        byte[] Write(Story story, Level level, string comment);
    }

    /// <summary>A save as read. It never changes, and may be asked from any thread.</summary>
    public interface ISave
    {
        /// <summary>The name of the map that the player stands in, to ask the part Maps for.</summary>
        string MapName { get; }

        /// <summary>What the list of saves shows for it: a line, and mostly a second one behind a line feed.</summary>
        string Comment { get; }

        /// <summary>How long the story had been played, in milliseconds: <see cref="Story.Played"/>.</summary>
        long Played { get; }

        /// <summary>
        /// What each key did: the lines by the number of their set and then by that of the key, as
        /// <see cref="Settings.IKeys.Line"/> gives them, empty for none. The last set is the one that was in use, so
        /// there is always one. No set at all when the save does not say it.
        /// </summary>
        IReadOnlyList<IReadOnlyList<string>> Keys { get; }

        /// <summary>
        /// The story as it was. It is new each time, and nothing in it is that of the level's: both can be asked for alone.
        /// </summary>
        Story Story();

        /// <summary>
        /// The level as it was, in which everybody and everything goes on from where it stood. It is new each time.
        /// </summary>
        /// <param name="map">The one of the name <see cref="MapName"/>.</param>
        /// <exception cref="InvalidDataException">What the map writes is not what the save was made with.</exception>
        Level Level(IMap map);
    }
}
