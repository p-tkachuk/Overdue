using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Saves;
using Overdue.Settings;

namespace Overdue.Flow
{
    /// <summary>Has the keys do what they did in the story of a save.</summary>
    internal sealed class StoryKeys
    {
        // How many keys there are, by the numbers of IKeys.
        private const int COUNT = 256;

        private readonly IKeys keys;

        public StoryKeys(IKeys keys)
        {
            this.keys = keys;
        }

        public void TakeFrom(ISave save)
        {
            keys.Restore();
            for (int set = 0; set < save.Keys.Count; set++)
            {
                if (set == 0)
                {
                    BindFirst(save.Keys[set]);
                }
                else if (keys.Push())
                {
                    BindAll(save.Keys[set]);
                }
            }
        }

        // The player may have chosen other keys since, so those of the save do not count for what he chooses them for.
        private void BindFirst(IReadOnlyList<string> lines)
        {
            IReadOnlyList<string> playersOwn = keys.Choosable;
            for (int key = 0; key < lines.Count; key++)
            {
                string line = lines[key];
                if (!string.IsNullOrEmpty(line) && !playersOwn.Contains(line, StringComparer.OrdinalIgnoreCase))
                {
                    keys.Bind(key, line);
                }
            }
        }

        // A new set has the lines of the one below it, so those of which the save has nothing are taken away.
        private void BindAll(IReadOnlyList<string> lines)
        {
            for (int key = 0; key < COUNT; key++)
            {
                keys.Bind(key, key < lines.Count ? lines[key] : string.Empty);
            }
        }
    }
}
