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
        /// <summary>A text; a mark with the name in it when the copy does not have it.</summary>
        string Text(string name);

        /// <summary>A table as bytes; empty when the copy does not have it.</summary>
        byte[] Table(string name);
    }
}
