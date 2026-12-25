using UnityEngine.InputSystem;

namespace Overdue.App
{
    /// <summary>Where the game's keys are on the keyboard.</summary>
    internal static class KeyPlaces
    {
        /// <summary>The game's name of each key, and the places that all count as it.</summary>
        public static readonly (string Name, Key[] Places)[] ALL =
        {
            ("a", new[] { Key.A }), ("b", new[] { Key.B }), ("c", new[] { Key.C }), ("d", new[] { Key.D }),
            ("e", new[] { Key.E }), ("f", new[] { Key.F }), ("g", new[] { Key.G }), ("h", new[] { Key.H }),
            ("i", new[] { Key.I }), ("j", new[] { Key.J }), ("k", new[] { Key.K }), ("l", new[] { Key.L }),
            ("m", new[] { Key.M }), ("n", new[] { Key.N }), ("o", new[] { Key.O }), ("p", new[] { Key.P }),
            ("q", new[] { Key.Q }), ("r", new[] { Key.R }), ("s", new[] { Key.S }), ("t", new[] { Key.T }),
            ("u", new[] { Key.U }), ("v", new[] { Key.V }), ("w", new[] { Key.W }), ("x", new[] { Key.X }),
            ("y", new[] { Key.Y }), ("z", new[] { Key.Z }), ("1", new[] { Key.Digit1 }), ("2", new[] { Key.Digit2 }),
            ("3", new[] { Key.Digit3 }), ("4", new[] { Key.Digit4 }), ("5", new[] { Key.Digit5 }),
            ("6", new[] { Key.Digit6 }), ("7", new[] { Key.Digit7 }), ("8", new[] { Key.Digit8 }),
            ("9", new[] { Key.Digit9 }), ("0", new[] { Key.Digit0 }), ("`", new[] { Key.Backquote }),
            ("-", new[] { Key.Minus }), ("=", new[] { Key.Equals }), ("[", new[] { Key.LeftBracket }),
            ("]", new[] { Key.RightBracket }), ("SEMICOLON", new[] { Key.Semicolon }), ("'", new[] { Key.Quote }),
            (",", new[] { Key.Comma }), (".", new[] { Key.Period }), ("/", new[] { Key.Slash }),
            ("\\", new[] { Key.Backslash }), ("TAB", new[] { Key.Tab }), ("ENTER", new[] { Key.Enter }),
            ("ESCAPE", new[] { Key.Escape }), ("SPACE", new[] { Key.Space }), ("BACKSPACE", new[] { Key.Backspace }),
            ("UPARROW", new[] { Key.UpArrow }), ("DOWNARROW", new[] { Key.DownArrow }),
            ("LEFTARROW", new[] { Key.LeftArrow }), ("RIGHTARROW", new[] { Key.RightArrow }),
            ("ALT", new[] { Key.LeftAlt, Key.RightAlt }), ("CTRL", new[] { Key.LeftCtrl, Key.RightCtrl }),
            ("SHIFT", new[] { Key.LeftShift, Key.RightShift }), ("F1", new[] { Key.F1 }), ("F2", new[] { Key.F2 }),
            ("F3", new[] { Key.F3 }), ("F4", new[] { Key.F4 }), ("F5", new[] { Key.F5 }), ("F6", new[] { Key.F6 }),
            ("F7", new[] { Key.F7 }), ("F8", new[] { Key.F8 }), ("F9", new[] { Key.F9 }), ("F10", new[] { Key.F10 }),
            ("F11", new[] { Key.F11 }), ("F12", new[] { Key.F12 }), ("INS", new[] { Key.Insert }),
            ("DEL", new[] { Key.Delete }), ("PGDN", new[] { Key.PageDown }), ("PGUP", new[] { Key.PageUp }),
            ("HOME", new[] { Key.Home }), ("END", new[] { Key.End }), ("PAUSE", new[] { Key.Pause }),
            ("KP_HOME", new[] { Key.Numpad7 }), ("KP_UPARROW", new[] { Key.Numpad8 }),
            ("KP_PGUP", new[] { Key.Numpad9 }), ("KP_LEFTARROW", new[] { Key.Numpad4 }),
            ("KP_5", new[] { Key.Numpad5 }), ("KP_RIGHTARROW", new[] { Key.Numpad6 }),
            ("KP_END", new[] { Key.Numpad1 }), ("KP_DOWNARROW", new[] { Key.Numpad2 }),
            ("KP_PGDN", new[] { Key.Numpad3 }), ("KP_ENTER", new[] { Key.NumpadEnter }),
            ("KP_INS", new[] { Key.Numpad0 }), ("KP_DEL", new[] { Key.NumpadPeriod }),
            ("KP_SLASH", new[] { Key.NumpadDivide }), ("*", new[] { Key.NumpadMultiply }),
            ("KP_MINUS", new[] { Key.NumpadMinus }), ("KP_PLUS", new[] { Key.NumpadPlus }),
        };
    }
}
