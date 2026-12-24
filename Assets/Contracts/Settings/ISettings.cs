using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>
    /// The variables of the game's console by their names, whose case does not count. The player's settings are 38 of
    /// them. Kept by the part Settings; changed by menus and by lines of the console, read by the parts they are for
    /// when they need them, and never copied.
    /// </summary>
    public interface ISettings
    {
        /// <summary>Goes up with every change, for who keeps something worked out from them.</summary>
        int Changes { get; }

        /// <summary>The user whose settings are in effect; null before the first <see cref="Load"/>.</summary>
        string User { get; }

        /// <summary>
        /// A part names a variable it goes by, with the value it has at first. If the variable exists, nothing changes.
        /// </summary>
        void Add(string name, string start);

        /// <summary>A variable's text; empty when there is none of that name.</summary>
        string Text(string name);

        /// <summary>The same as a number; 0 when it is none.</summary>
        float Number(string name);

        /// <summary>Changes a variable, or makes it.</summary>
        void Set(string name, string value);

        /// <summary>The same with a number, in the game's way of writing one.</summary>
        void Set(string name, float value);

        /// <summary>The value that one of the 38 settings has at first; 0 for another name.</summary>
        float Start(string setting);

        /// <summary>Between which values a slider moves one of the 38 settings.</summary>
        /// <returns>False for a setting that has no such range, and for another name.</returns>
        bool TryRange(string setting, out float lowest, out float highest);

        /// <summary>
        /// Puts settings to use: copies them into the variables of the same name without its beginning. Asked for the
        /// program's when the menu closes or has changed one; for a view's whenever that view begins: the leader starts
        /// to walk or stops, another one leads, a level is entered; and for the standing one's as the menu closes too.
        /// </summary>
        void Apply(SettingsFor use);

        /// <summary>The names of the users there are, sorted.</summary>
        IReadOnlyList<string> Users();

        /// <summary>Whether a user can be called that.</summary>
        bool IsUserName(string name);

        /// <summary>
        /// Takes the settings and keys of a user of the game, who may be new. The first time it reads the game's own
        /// lines too: App asks when every part has added its commands, as these are carried out. There is no level
        /// then.
        /// </summary>
        /// <exception cref="System.ArgumentException">Nobody can be called that.</exception>
        void Load(string user);

        /// <summary>
        /// Writes the settings of all users and those of this one, with the keys he has chosen and none that a story
        /// has bound. Asked as the menu closes.
        /// </summary>
        void Save();
    }

    /// <summary>What settings are for.</summary>
    public enum SettingsFor
    {
        /// <summary>The picture, the sound and the rest of the program.</summary>
        Program,

        /// <summary>The view while the leader walks.</summary>
        Walking,

        /// <summary>The view while the leader stands.</summary>
        Standing,
    }
}
