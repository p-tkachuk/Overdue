using System;

namespace Overdue.Asking
{
    /// <summary>
    /// The commands that the game's data calls by name, whatever their case. Kept by Play, which makes one table for
    /// the dialogs and one for the console; each part adds those it carries out. A name that nobody added is counted
    /// and logged once.
    /// </summary>
    public interface ICommands
    {
        void Add(string name, Action<ICall> command);

        /// <summary>Whether somebody has added the name, for who has another use for it if not.</summary>
        bool Has(string name);

        /// <returns>Whether somebody carries it out.</returns>
        bool Run(ICall call);
    }

    /// <summary>
    /// One command as the data gives it: its name and its arguments, which are the words behind it. Kept by whoever
    /// reads the line, the part Settings for the console's and the part Dialogs for the dialogs'.
    /// </summary>
    public interface ICall
    {
        string Name { get; }

        /// <summary>How many arguments it has.</summary>
        int Count { get; }

        /// <summary>
        /// All that stands behind the name as it is written, quotes and all, for a command that reads its line in a way
        /// of its own; empty for nothing.
        /// </summary>
        string Rest { get; }

        /// <summary>
        /// An argument as a text. In a line of a dialog the name of a text variable stands for its text. Empty for an
        /// argument that is not there.
        /// </summary>
        string Text(int index);

        /// <summary>
        /// An argument as a number, for which a variable's name may stand. 0 for one that is not there.
        /// </summary>
        double Number(int index);

        /// <summary>
        /// An argument as it is written, without the quotes round it, for one that is a name and nothing else. Empty
        /// for one that is not there.
        /// </summary>
        string Word(int index);

        /// <summary>
        /// Answers into the variable that an argument names. Nothing happens when the argument is not there.
        /// </summary>
        void Answer(int index, double value);

        /// <summary>The same for the variable of a text.</summary>
        void Answer(int index, string text);
    }
}
