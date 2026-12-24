using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>The names of the keys, by the numbers that the game's saves have for them.</summary>
    internal static class KeyNames
    {
        /// <summary>All numbers are below this.</summary>
        public const int COUNT = 256;

        private const string SEMICOLON = "SEMICOLON";

        // Names whose numbers follow each other, with the number of the first.
        private static readonly (int First, string Names)[] ROWS =
        {
            (9, "TAB"),
            (13, "ENTER"),
            (27, "ESCAPE"),
            (32, "SPACE"),
            (127, "BACKSPACE UPARROW DOWNARROW LEFTARROW RIGHTARROW ALT CTRL SHIFT"),
            (135, "F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12"),
            (147, "INS DEL PGDN PGUP HOME END"),
            (160, "KP_HOME KP_UPARROW KP_PGUP KP_LEFTARROW KP_5 KP_RIGHTARROW KP_END KP_DOWNARROW KP_PGDN"),
            (169, "KP_ENTER KP_INS KP_DEL KP_SLASH KP_MINUS KP_PLUS"),
            (200, "MOUSE1 MOUSE2 MOUSE3"),
            (239, "MWHEELDOWN MWHEELUP"),
            (255, "PAUSE"),
        };

        // Null for a number that belongs to no key.
        private static readonly string[] NAMES = ListNames();

        private static readonly IReadOnlyDictionary<string, int> NUMBERS = ListNumbers();

        /// <summary>The name of a key that is one.</summary>
        public static string NameOf(int key) => NAMES[key];

        /// <summary>Finds the number of a key by its name, whose case does not count.</summary>
        /// <returns>Whether there is such a key.</returns>
        public static bool TryFind(string name, out int key) => NUMBERS.TryGetValue(name, out key);

        private static string[] ListNames()
        {
            var names = new string[COUNT];
            for (char character = '!'; character <= '~'; character++)
            {
                // A capital is on the key of its small letter.
                if (character < 'A' || character > 'Z')
                {
                    names[character] = character.ToString();
                }
            }

            names[';'] = SEMICOLON;
            foreach ((int first, string row) in ROWS)
            {
                row.Split(' ').CopyTo(names, first);
            }

            return names;
        }

        private static IReadOnlyDictionary<string, int> ListNumbers()
        {
            var numbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { ";", ';' } };
            for (int key = 0; key < COUNT; key++)
            {
                if (NAMES[key] != null)
                {
                    numbers.Add(NAMES[key], key);
                }
            }

            return numbers;
        }
    }
}
