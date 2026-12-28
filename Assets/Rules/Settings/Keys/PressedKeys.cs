namespace Overdue.Settings
{
    /// <summary>The keys that are down, and what they send as they go down and up.</summary>
    internal sealed class PressedKeys
    {
        private const char DOWN = '+';
        private const char UP = '-';

        private readonly KeySets sets;
        private readonly GameConsole console;

        // For each key the line that it had as it went down; null for one that is up.
        private readonly string[] sent = new string[KeyNames.COUNT];

        public PressedKeys(KeySets sets, GameConsole console)
        {
            this.sets = sets;
            this.console = console;
        }

        /// <summary>
        /// A key goes down, or is told of again while it is down. Then only a line that is not for holding is sent, and
        /// it does not count when the key goes up.
        /// </summary>
        public void Press(int key)
        {
            string line = sets.Line(sets.InUse, key);
            bool isDown = sent[key] != null;
            if (isDown && IsForHolding(line))
            {
                return;
            }

            if (!isDown)
            {
                sent[key] = line;
            }

            Send(line, key);
        }

        public void Release(int key)
        {
            string line = sent[key];
            sent[key] = null;
            if (line != null && IsForHolding(line))
            {
                console.Add(UP + line.Substring(1), key);
            }
        }

        private static bool IsForHolding(string line) => line.Length > 0 && line[0] == DOWN;

        // Only a line that is taken back as the key goes up has to know its key.
        private void Send(string line, int key)
        {
            if (IsForHolding(line))
            {
                console.Add(line, key);
            }
            else if (line.Length > 0)
            {
                console.Add(line);
            }
        }
    }
}
