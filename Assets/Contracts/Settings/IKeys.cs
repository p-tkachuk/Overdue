using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>
    /// Which key does what. A key has a name, whose case does not count, and a line of the console that it is bound to.
    /// There are up to four sets of such lines, one over the other, and the topmost is in use. A story binds keys in
    /// them as it likes; the player's own keys are kept beside them. Kept by the part Settings; told of keys by Play,
    /// asked by the parts that go by buttons, by menus, by tools and by saves.
    /// </summary>
    public interface IKeys
    {
        /// <summary>
        /// A key goes down. Its line is put on the console. For a key that is down already, which Play tells of again
        /// and again for a few of them, that is so only if the line does not begin with "+". Asked unless a menu or a
        /// tool has the keys, also while a scene, a talk or a battle holds the player: what they show binds keys of its
        /// own.
        /// </summary>
        void Press(string key);

        /// <summary>
        /// A key goes up. Always asked, whoever has the keys, and afterwards for a key that went up while a level was
        /// loading: something it holds has to be let go.
        /// </summary>
        void Release(string key);

        /// <summary>What a button of the game does in this frame. Another name does nothing.</summary>
        ButtonState Button(string name);

        /// <summary>Which set is in use, counted from 0.</summary>
        int InUse { get; }

        /// <summary>A key's line in a set, by the key's number, as saves write them; empty for none.</summary>
        string Line(int set, int key);

        /// <summary>Binds a key in the set in use; an empty line takes its line away. The player's keys stay.</summary>
        void Bind(string key, string line);

        /// <summary>
        /// The same by the number of the key, for the lines of a save. A number below 0 or above 255 does nothing.
        /// </summary>
        void Bind(int key, string line);

        /// <summary>Puts a new set over the one in use, at first with the same lines.</summary>
        /// <returns>False when there are four already.</returns>
        bool Push();

        /// <summary>
        /// Takes a set away, whether or not others lie over it. The first stays, and a set that is not there is
        /// nothing.
        /// </summary>
        void Remove(int set);

        /// <summary>
        /// A story begins or is loaded: every set but the first goes, and each key has the line again that the game's
        /// files and the user's gave it, or the player chose.
        /// </summary>
        void Restore();

        /// <summary>The lines whose keys the player chooses, in their order in a user's file.</summary>
        IReadOnlyList<string> Choosable { get; }

        /// <summary>
        /// The keys the player has for such a line, whatever a story does with them now: always three names, first two
        /// of keys and then one of a button of the mouse, each empty where there is none. The fixed keys are left
        /// out.
        /// </summary>
        IReadOnlyList<string> KeysOf(string line);

        /// <summary>The same as the game's own files have them, for who wants them back.</summary>
        IReadOnlyList<string> FirstKeysOf(string line);

        /// <summary>
        /// The player chooses the keys for such a line. Those he had for it lose it, but for the fixed one. It counts
        /// at once and for good.
        /// </summary>
        /// <param name="keys">Any number of names; empty ones are passed over.</param>
        void Choose(string line, IReadOnlyList<string> keys);
    }

    /// <summary>What a button does in this frame. All three can be true at once.</summary>
    public readonly struct ButtonState
    {
        public ButtonState(bool isHeld, bool wasPressed, bool wasReleased)
        {
            IsHeld = isHeld;
            WasPressed = wasPressed;
            WasReleased = wasReleased;
        }

        public bool IsHeld { get; }

        /// <summary>Whether it went down in this frame.</summary>
        public bool WasPressed { get; }

        /// <summary>Whether it was let go in this frame.</summary>
        public bool WasReleased { get; }
    }
}
