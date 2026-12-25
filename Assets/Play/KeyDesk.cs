using System.Collections.Generic;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>Passes the keys of each frame on to what they are bound to.</summary>
    internal sealed class KeyDesk
    {
        private readonly IKeys keys;

        // What went up while a level was loading.
        private readonly List<string> late = new List<string>();

        public KeyDesk(IKeys keys)
        {
            this.keys = keys;
        }

        /// <param name="areTheGames">
        /// False while a menu or a tool has the keys. One that goes up is told all the same, as it may hold something.
        /// </param>
        public void Pass(IReadOnlyList<KeyChange> changes, bool areTheGames)
        {
            foreach (string key in late)
            {
                keys.Release(key);
            }

            late.Clear();
            for (int index = 0; index < changes.Count; index++)
            {
                KeyChange change = changes[index];
                if (!change.IsDown)
                {
                    keys.Release(change.Key);
                }
                else if (areTheGames)
                {
                    keys.Press(change.Key);
                }
            }
        }

        /// <summary>The same while a level is loading: nothing is pressed, and what goes up is told afterwards.</summary>
        public void Keep(IReadOnlyList<KeyChange> changes)
        {
            for (int index = 0; index < changes.Count; index++)
            {
                if (!changes[index].IsDown)
                {
                    late.Add(changes[index].Key);
                }
            }
        }
    }
}
