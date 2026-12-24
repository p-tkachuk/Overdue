using System;
using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>The buttons of the game, with two commands for each: one to hold it and one to let it go.</summary>
    internal sealed class Buttons
    {
        private const string HOLD = "+";
        private const string LET_GO = "-";

        private static readonly string[] NAMES =
        {
            "forward", "back", "moveleft", "moveright", "moveup", "movedown", "left", "right", "speed", "actiona",
            "mlook", "lmb", "rmb", "cmb",
        };

        private readonly HeldButton[] all = new HeldButton[NAMES.Length];
        private readonly Dictionary<string, HeldButton> byName =
            new Dictionary<string, HeldButton>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Action<int>> commands =
            new Dictionary<string, Action<int>>(StringComparer.OrdinalIgnoreCase);

        public Buttons()
        {
            for (int index = 0; index < all.Length; index++)
            {
                var button = new HeldButton();
                all[index] = button;
                byName.Add(NAMES[index], button);
                commands.Add(HOLD + NAMES[index], button.Press);
                commands.Add(LET_GO + NAMES[index], button.Release);
            }
        }

        /// <summary>What a button does since the last <see cref="BeginRun"/>; nothing for another name.</summary>
        public ButtonState State(string name) =>
            byName.TryGetValue(name, out HeldButton button) ? button.State : default;

        public void BeginRun()
        {
            foreach (HeldButton button in all)
            {
                button.BeginRun();
            }
        }

        /// <returns>Whether the line is for one of them.</returns>
        public bool TryRun(Line line)
        {
            bool isOurs = commands.TryGetValue(line.Name, out Action<int> command);
            command?.Invoke(line.Key);
            return isOurs;
        }
    }
}
