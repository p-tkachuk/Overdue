using System.Collections.Generic;

namespace Overdue.Files
{
    /// <summary>
    /// The texts and tables of the installed copy that are in none of its data files, each by a name of ours. Where
    /// they lie is a list in one file, which no part needs to know. A part's tests bring made-up texts, and no part
    /// types a sentence or a table of the game's into its code. Kept by the part Files; asked by every part that shows
    /// such a text or goes by such a table.
    /// </summary>
    public interface IGameTexts
    {
        /// <summary>
        /// The programs of this copy that are missing or are others than the list was made for, by their file's name.
        /// None for the supported version of the game; with others, texts and tables may be wrong.
        /// </summary>
        IReadOnlyList<string> Differing { get; }

        /// <summary>A text; a mark with the name in it when the copy does not have it.</summary>
        /// <param name="values">What is put into the text's places, in their order.</param>
        string Text(string name, params object[] values);

        /// <summary>Whether the copy has a text, for a caller that can do without it.</summary>
        bool HasText(string name);

        /// <summary>A table as bytes; empty when the copy does not have it. Nobody writes into it.</summary>
        byte[] Table(string name);
    }
}
