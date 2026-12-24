namespace Overdue.Settings
{
    /// <summary>
    /// The player's settings as the game keeps them. Kept by the part Settings; changed by menus, read by the parts they
    /// are for when they need them, and never copied.
    /// </summary>
    public interface ISettings
    {
        /// <summary>Goes up with every change, for who keeps something worked out from them.</summary>
        int Changes { get; }

        /// <summary>A setting by its name in the game's file.</summary>
        string Text(string name);

        /// <summary>The same as a number.</summary>
        float Number(string name);

        void Set(string name, string value);

        /// <summary>Takes the settings of a user of the game.</summary>
        void Load(string user);

        void Save();
    }
}
