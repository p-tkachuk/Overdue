using System;
using System.Collections.Generic;
using Overdue.Settings;

namespace Overdue.Play
{
    /// <summary>Passes the keys of each frame on to who takes them, or to what they are bound to.</summary>
    internal sealed class KeyDesk
    {
        private readonly IKeys keys;
        private readonly Func<string, bool> takes;

        // What went up while a level was loading.
        private readonly List<string> late = new List<string>();

        /// <param name="takes">
        /// Gets each key that goes down while the game has the keys, and says whether it is for nobody else.
        /// </param>
        public KeyDesk(IKeys keys, Func<string, bool> takes)
        {
            this.keys = keys;
            this.takes = takes;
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
                else if (areTheGames && !takes(change.Key))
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
