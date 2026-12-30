using System;
using System.Collections.Generic;
using Overdue.Pictures;

namespace Overdue.Flow
{
    /// <summary>
    /// The saved games of the user that he can go on with, for the page that lists them. Kept by the part Flow, which
    /// knows where they lie; asked by Menus. <see cref="IFlow"/> writes and loads them.
    /// </summary>
    public interface ISavedGames
    {
        /// <summary>
        /// Those that are in a slot, and those that the game has made by itself, as they are on the disk now, the last
        /// written first. A file that cannot be read is left out. Their pictures are read behind it.
        /// </summary>
        IReadOnlyList<SavedGame> All();

        /// <summary>
        /// The picture that was saved with one; null when there is none, as for all that the game made by itself, and
        /// as long as it is being read. It never waits, so it can be asked in every frame.
        /// </summary>
        Picture PictureOf(SavedGame game);
    }

    /// <summary>What the list says of a saved game.</summary>
    public sealed class SavedGame
    {
        public SavedGame(string name, int? slot, string comment, long played, DateTime written, string file)
        {
            Name = name;
            Slot = slot;
            Comment = comment;
            Played = played;
            Written = written;
            File = file;
        }

        /// <summary>What <see cref="IFlow.Load"/> takes.</summary>
        public string Name { get; }

        /// <summary>Null for one that the game has made by itself, on the way to another map.</summary>
        public int? Slot { get; }

        /// <summary>See <see cref="Saves.ISave.Comment"/>.</summary>
        public string Comment { get; }

        /// <summary>How long the story had been played, in milliseconds.</summary>
        public long Played { get; }

        /// <summary>When it was written, by the clock on the wall.</summary>
        public DateTime Written { get; }

        /// <summary>What its file is called, with its ending and without its folder. The player reads it.</summary>
        public string File { get; }
    }
}
