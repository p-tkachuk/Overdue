namespace Overdue.Asking
{
    /// <summary>
    /// What a part asks of parts it does not know. Kept by Play, which hands it on, and in tests by a list; asked by
    /// every part.
    /// </summary>
    public interface IRequests
    {
        /// <summary>Runs a line on the console.</summary>
        void RunLine(string line);

        /// <summary>Runs an entry of the dialogs.</summary>
        void RunEntry(string entry);

        /// <summary>Goes to another map, or to another start in it.</summary>
        void Go(string mapName, string start);

        /// <summary>Starts a battle, by its name.</summary>
        void Fight(string battle);
    }
}
