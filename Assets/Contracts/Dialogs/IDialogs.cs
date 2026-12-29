using System.Collections.Generic;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The dialogs of the game: small programs in its data that let people talk, ask for scenes, battles and shops, and
    /// remember the story. Kept by the part Dialogs, one for the program; asked by Play.
    /// </summary>
    public interface IDialogs
    {
        /// <summary>
        /// Takes up a story, one just made or one of a save, and reads the files whose entries last. No entry runs.
        /// What was taken up before is over, and the commands of this part go to the new one from now on.
        /// </summary>
        IDialogsRun Begin(Story story);

        /// <summary>
        /// What stands behind some commands at one place, wherever the entries of a file call them, so that what it
        /// names can be read ahead. Nothing runs, and what is taken up stays as it is. May be asked from any thread.
        /// </summary>
        /// <param name="file">As dialogs name one: from their own folder, without ending.</param>
        /// <param name="commands">The names of the commands. Case does not count.</param>
        /// <param name="argument">Which argument of theirs, 0 for the first.</param>
        /// <returns>
        /// Each word once. Those are left out that are the name of a text, as nobody knows before what will be in it.
        /// None for a file that is not there or is broken.
        /// </returns>
        IReadOnlyCollection<string> CalledWith(string file, IReadOnlyCollection<string> commands, int argument);

        /// <summary>The same for all that stands behind one command, call by call.</summary>
        /// <returns>
        /// The words of each call as they stand there. A call with the name of a text in it is left out.
        /// </returns>
        IReadOnlyList<IReadOnlyList<string>> CallsOf(string file, string command);
    }

    /// <summary>
    /// The dialogs of one story. An entry is a switch, which is a row of commands, or a window; it is called by a text
    /// such as "12:0100", its bank and its number in it, or by both in one number, 120100. An entry can ask for another
    /// one, also for the one that is running. Whatever is asked here may be asked while an entry runs, but for the
    /// methods about levels.
    /// </summary>
    public interface IDialogsRun
    {
        /// <summary>
        /// The number of the entity that the player pointed at last, for the entry that asks; 0 for none. Written by
        /// Play.
        /// </summary>
        int PointedAt { get; set; }

        /// <summary>
        /// The number of the open window whose turn it is in <see cref="Frame"/>, so that an entry runs now which the
        /// window runs in every frame. 0 when it is no window's turn.
        /// </summary>
        int WindowInTurn { get; }

        /// <summary>
        /// Runs the entry that sets up a new game. Asked once for a story, before the first level is entered, and not
        /// for the story of a save.
        /// </summary>
        void SetUp();

        /// <summary>
        /// Leaves the level: closes the windows, which can run entries and hand lines to the console, and forgets the
        /// entries, numbers and texts that are only the level's. Nothing happens when no level was entered.
        /// </summary>
        void Leave();

        /// <summary>
        /// Enters a level: reads its file. Its own entry is not run: Play does that last of all, with
        /// <see cref="Run(string)"/>.
        /// </summary>
        /// <param name="mapName">The map's name, without folder and ending.</param>
        void Enter(string mapName);

        /// <summary>
        /// Enters the level of a save: reads the files that are open in the story, and has its windows go on.
        /// </summary>
        void Continue(string mapName);

        /// <summary>
        /// Reads one more file, whose entries are there from now on until the level is left, and are read again for a
        /// save of it. An open window that has the number of one of them is gone. A file that is not there changes nothing.
        /// </summary>
        /// <param name="name">As dialogs name one: from their own folder, without ending.</param>
        void Read(string name);

        /// <summary>Runs an entry.</summary>
        /// <returns>False when there is no such entry, and nothing happens.</returns>
        bool Run(string entry);

        /// <summary>
        /// One frame: the open windows do what they do again and again. Asked by Play once a frame while the windows
        /// are to be seen, so not while a menu or a shop covers them.
        /// </summary>
        void Frame();

        /// <summary>
        /// What the open windows show now, by their places. Worked out when it is asked, so asked once a frame.
        /// </summary>
        IReadOnlyList<WindowPage> Pages();

        /// <summary>
        /// The player has taken a choice of an open window: the window closes, and what is behind the choice runs.
        /// Nothing happens when the window does not show the choice.
        /// </summary>
        void Choose(int window, int choice);

        /// <summary>
        /// The player goes on from an open window without a choice: the window closes, and the entry that follows it
        /// runs, if there is one. Nothing happens while the window shows a choice.
        /// </summary>
        void GoOn(int window);

        /// <summary>Closes a window. Nothing happens when it is not open.</summary>
        void Close(int window);

        /// <summary>Closes all windows.</summary>
        void CloseAll();

        /// <summary>
        /// A number by a name as dialogs write it: a variable, an element of an array, or one of the names that stand
        /// for something, such as the clock. 0 for a name that nobody knows.
        /// </summary>
        double Number(string name);

        /// <summary>Sets the number of a variable or of an element of an array.</summary>
        void Set(string name, double number);

        /// <summary>
        /// A text by a name as dialogs write it, with the "$" at its end; empty for one that nobody knows.
        /// </summary>
        string Text(string name);

        /// <summary>Sets the text of a variable.</summary>
        void Set(string name, string text);
    }
}
