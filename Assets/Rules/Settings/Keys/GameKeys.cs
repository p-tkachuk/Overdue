using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>The keys as the other parts know them: by their names, and those of a save by their numbers.</summary>
    internal sealed class GameKeys : IKeys
    {
        private readonly KeySets sets;
        private readonly PlayersKeys playersKeys;
        private readonly PressedKeys pressed;
        private readonly Buttons buttons;

        public GameKeys(KeySets sets, PlayersKeys playersKeys, PressedKeys pressed, Buttons buttons)
        {
            this.sets = sets;
            this.playersKeys = playersKeys;
            this.pressed = pressed;
            this.buttons = buttons;
        }

        public int InUse => sets.InUse;

        public IReadOnlyList<string> Choosable => ChoosableLines.ALL;

        public void Press(string key)
        {
            if (KeyNames.TryFind(key, out int number))
            {
                pressed.Press(number);
            }
        }

        public void Release(string key)
        {
            if (KeyNames.TryFind(key, out int number))
            {
                pressed.Release(number);
            }
        }

        public ButtonState Button(string name) => buttons.State(name);

        public string Line(int set, int key) => sets.Line(set, key);

        public void Bind(string key, string line)
        {
            if (KeyNames.TryFind(key, out int number))
            {
                sets.Bind(number, line);
            }
        }

        public void Bind(int key, string line) => sets.Bind(key, line);

        public bool Push() => sets.Push();

        public void Remove(int set) => sets.Remove(set);

        public void Restore()
        {
            sets.RemoveOthers();
            playersKeys.Restore();
        }

        public IReadOnlyList<string> KeysOf(string line) => playersKeys.KeysOf(line);

        public IReadOnlyList<string> FirstKeysOf(string line) => playersKeys.FirstKeysOf(line);

        public void Choose(string line, IReadOnlyList<string> keys) => playersKeys.Choose(line, keys);
    }
}
