using System;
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

        /// <summary>
        /// The save of a story alone, made while the player leaves a level for the next map. He goes on with it there.
        /// The story is changed no more than by the other one, and it is asked from the same thread. The leader stands
        /// first among the members in it, whatever his place in the party, as the original can crash on one without that.
        /// </summary>
        /// <param name="level">The one that is left. Only where the party stands in it is asked.</param>
        /// <param name="comment">See <see cref="ISave.Comment"/>. It is kept whole.</param>
        /// <param name="line">See <see cref="ISave.Line"/>.</param>
        /// <param name="written">See <see cref="ISave.Written"/>.</param>
        /// <param name="keepsGone">
        /// Whether it has <see cref="Story.Gone"/> too, which the game's own never has. One that has it gives it back.
        /// </param>
        /// <returns>The whole file.</returns>
        byte[] Write(
            Story story, Level level, string comment, string line, DateTime written, bool keepsGone = false);
    }

    /// <summary>
    /// A save as read. It never changes, and may be asked from any thread. There are two kinds: with a level, in which
    /// the player goes on where he stood, and with a story alone and a <see cref="Line"/>.
    /// </summary>
    public interface ISave
    {
        /// <summary>
        /// The name of the map that the player stands in, to ask the part Maps for. Null for a story alone.
        /// </summary>
        string MapName { get; }

        /// <summary>
        /// The line of the console that leads the player on, into a map as nobody has been in it yet, such as
        /// "map hall fromyard". Null for a save with a level.
        /// </summary>
        string Line { get; }

        /// <summary>
        /// When it was written, by the clock on the wall and in UTC, as the save itself tells it. Null for a save with
        /// a level, which does not.
        /// </summary>
        DateTime? Written { get; }

        /// <summary>
        /// What the list of saves shows for it: a line, and mostly a second one behind a line feed. For a story alone it
        /// is pieces with a "|" between them: what it is called, what comes there, and who is in the party.
        /// </summary>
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
        /// <exception cref="InvalidOperationException">It is a story alone.</exception>
        Level Level(IMap map);
    }
}
