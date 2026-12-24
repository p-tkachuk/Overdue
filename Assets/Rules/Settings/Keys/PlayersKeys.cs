using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>
    /// The lines that the game's and the user's files and the player's choices have given to keys, whatever a story
    /// binds. What changes here changes in the first set too.
    /// </summary>
    internal sealed class PlayersKeys : IKeyBinder
    {
        // How many keys the player is shown for a line, before the button of the mouse.
        private const int SHOWN_KEYS = 2;

        private const string FIRST_MOUSE_BUTTON = "MOUSE1";
        private const string LAST_MOUSE_BUTTON = "MOUSE3";

        private readonly KeyLines own = new KeyLines();
        private readonly KeyLines ofGame = new KeyLines();
        private readonly KeyLines firstSet;
        private readonly KeyLines[] both;

        public PlayersKeys(KeyLines firstSet)
        {
            this.firstSet = firstSet;
            both = new[] { own, firstSet };
        }

        public void Bind(int key, string line)
        {
            foreach (KeyLines lines in both)
            {
                lines[key] = line;
            }
        }

        public void UnbindAll()
        {
            foreach (KeyLines lines in both)
            {
                lines.Clear();
            }
        }

        /// <summary>
        /// Takes the choosable lines from all keys but the fixed ones, as a user's file says the others.
        /// </summary>
        public void ForgetChosen()
        {
            foreach (string line in ChoosableLines.ALL)
            {
                Take(line);
            }

            foreach (string line in ChoosableLines.ALL)
            {
                BindFixedKey(line);
            }
        }

        /// <summary>Gives a line to these keys and to no others but the fixed one.</summary>
        /// <param name="names">Those that are none of a key are passed over.</param>
        public void Choose(string line, IReadOnlyList<string> names)
        {
            if (!ChoosableLines.TryFind(line, out string chosen))
            {
                return;
            }

            Take(chosen);
            foreach (string name in names)
            {
                if (KeyNames.TryFind(name, out int key))
                {
                    Bind(key, chosen);
                }
            }

            BindFixedKey(chosen);
        }

        /// <summary>From now on the keys as they are count as those of the game's own files.</summary>
        public void RememberAsGames() => ofGame.CopyFrom(own);

        /// <summary>Puts all lines back into the first set.</summary>
        public void Restore() => firstSet.CopyFrom(own);

        /// <summary>The names that the player is shown for a line: two keys and a button of the mouse.</summary>
        public IReadOnlyList<string> KeysOf(string line) => KeysOf(line, own);

        /// <summary>The same as the game's own files have them.</summary>
        public IReadOnlyList<string> FirstKeysOf(string line) => KeysOf(line, ofGame);

        private static IReadOnlyList<string> KeysOf(string line, KeyLines lines)
        {
            var names = new[] { string.Empty, string.Empty, string.Empty };
            if (!ChoosableLines.TryFind(line, out string chosen))
            {
                return names;
            }

            KeyNames.TryFind(FIRST_MOUSE_BUTTON, out int firstButton);
            KeyNames.TryFind(LAST_MOUSE_BUTTON, out int lastButton);
            int keys = 0;
            for (int key = 0; key < KeyNames.COUNT; key++)
            {
                if (!KeyLines.AreSame(lines[key], chosen) || ChoosableLines.IsFixedKey(key))
                {
                    continue;
                }

                if (key >= firstButton && key <= lastButton)
                {
                    // Of several buttons the first one counts.
                    names[SHOWN_KEYS] = names[SHOWN_KEYS].Length > 0 ? names[SHOWN_KEYS] : KeyNames.NameOf(key);
                }
                else if (keys < SHOWN_KEYS)
                {
                    names[keys] = KeyNames.NameOf(key);
                    keys++;
                }
            }

            return names;
        }

        private void Take(string line)
        {
            foreach (KeyLines lines in both)
            {
                lines.Take(line);
            }
        }

        private void BindFixedKey(string line)
        {
            if (ChoosableLines.TryFindFixedKey(line, out int key))
            {
                Bind(key, line);
            }
        }
    }
}
