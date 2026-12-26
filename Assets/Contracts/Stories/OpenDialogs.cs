using System;
using System.Collections.Generic;

namespace Overdue.Stories
{
    /// <summary>
    /// The files and windows of the dialogs that are open, and when the level was entered: what a save has to have so
    /// that they go on. Written by the part Dialogs and by Saves. New, nothing is open.
    /// </summary>
    public sealed class OpenDialogs
    {
        /// <summary>How many windows can be open.</summary>
        public const int PLACES = 40;

        private readonly OpenWindow[] windows = new OpenWindow[PLACES];

        /// <summary>
        /// The windows by their places. A window has the first place that was free when it opened, and keeps it until
        /// it is closed. No two have the same number, but for 0 where none is.
        /// </summary>
        public IReadOnlyList<OpenWindow> Windows => windows;

        /// <summary>
        /// The files whose entries go as the level is left, the newest first: the level's own and those that were read
        /// besides. They are named as dialogs name them, by their path from the folder of the dialogs without the
        /// ending; a battle's begins with "../battle/".
        /// </summary>
        public IList<string> Files { get; } = new List<string>();

        /// <summary><see cref="Story.Played"/> as the level was entered.</summary>
        public long LevelEntered { get; set; }

        /// <summary>Puts a window into a place, or with none empties it.</summary>
        public void Put(int place, OpenWindow window) => windows[place] = window;

        /// <summary>The place of a window; -1 for one that is not open.</summary>
        public int Find(int number) => number == 0 ? -1 : Array.FindIndex(windows, one => one.Number == number);
    }

    /// <summary>A window that is open.</summary>
    public readonly struct OpenWindow
    {
        public OpenWindow(int number, long opened)
        {
            Number = number;
            Opened = opened;
        }

        /// <summary>The number of its entry; 0 for no window.</summary>
        public int Number { get; }

        /// <summary><see cref="Story.Played"/> as it opened.</summary>
        public long Opened { get; }
    }
}
