using Overdue.Levels;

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

        /// <summary>The player has chosen somebody or something: runs that entry of the dialogs with it.</summary>
        void Talk(Entity with, string entry);

        /// <summary>The player has chosen something to pick up, or a chest to open.</summary>
        void PickUp(Entity thing);
    }
}
