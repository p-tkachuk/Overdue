namespace Overdue.Battles
{
    /// <summary>
    /// The commands by which the dialogs of a battle, and lines of the console, ask about it and change it. Kept by the
    /// part Battles, one for the program; asked by the running battle. They are in the tables from the beginning on.
    /// While no battle goes on they change nothing in one, and what they answer is that there is nobody.
    /// </summary>
    public interface IBattleCommands
    {
        /// <summary>A battle begins, or it is over.</summary>
        /// <param name="battle">Null for none. Its spots are there already.</param>
        /// <param name="course">Null for none.</param>
        void Take(Battle battle, ICourse course);
    }
}
