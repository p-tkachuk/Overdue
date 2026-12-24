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

    /// <summary>One command as the data gives it.</summary>
    public interface ICall
    {
        string Name { get; }

        /// <summary>How many arguments it has.</summary>
        int Count { get; }

        /// <summary>An argument as a text.</summary>
        string Text(int index);

        /// <summary>An argument as a number.</summary>
        double Number(int index);

        /// <summary>Answers into the variable that an argument names.</summary>
        void Answer(int index, double value);
    }
}
