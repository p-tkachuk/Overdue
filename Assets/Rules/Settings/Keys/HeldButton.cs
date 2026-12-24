using System.Collections.Generic;

namespace Overdue.Settings
{
    /// <summary>A button of the game, and who holds it.</summary>
    internal sealed class HeldButton
    {
        // The numbers of keys, and NO_KEY for a line that no key has sent.
        private readonly List<int> holders = new List<int>();

        private bool wasPressed;
        private bool wasReleased;

        public ButtonState State => new ButtonState(holders.Count > 0, wasPressed, wasReleased);

        /// <summary>What was pressed and released before is over.</summary>
        public void BeginRun()
        {
            wasPressed = false;
            wasReleased = false;
        }

        public void Press(int key)
        {
            if (!holders.Contains(key))
            {
                wasPressed |= holders.Count == 0;
                holders.Add(key);
            }
        }

        /// <summary>A key lets go of it. Without a key, all do.</summary>
        public void Release(int key)
        {
            bool wasHeld = holders.Count > 0;
            if (key == Line.NO_KEY)
            {
                holders.Clear();
            }
            else
            {
                holders.Remove(key);
            }

            wasReleased |= wasHeld && holders.Count == 0;
        }
    }
}
