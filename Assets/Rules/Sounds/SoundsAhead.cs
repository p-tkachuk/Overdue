using System;
using System.Collections.Generic;
using Overdue.Files;
using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>
    /// Has sounds read before they are needed, and tells of the packed ones among them when they have been. It may be
    /// asked from any thread.
    /// </summary>
    internal sealed class SoundsAhead
    {
        // What stands between the names where there are several.
        private const char BETWEEN = ';';

        private readonly IKept<Sound> store;

        // The names of the packed ones that were asked for and not told of yet. Whoever uses it locks it.
        private readonly HashSet<string> awaited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public SoundsAhead(IKept<Sound> store)
        {
            this.store = store;
        }

        public void Ask(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            store.Ahead(name);

            // Only after that, so that all that stand there are read when the store is ready.
            if (SoundPath.IsPacked(name))
            {
                lock (awaited)
                {
                    awaited.Add(name);
                }
            }
        }

        /// <summary>Asks for all that a level can be heard with.</summary>
        public void Ask(Level level)
        {
            var names = new HashSet<string>(StepNames.All, StringComparer.OrdinalIgnoreCase);
            foreach (Entity entity in level.Entities)
            {
                names.Add(entity.Hum ?? string.Empty);
                names.UnionWith(SoundWords.Text(entity, SoundWords.NOISE).Split(BETWEEN));
                names.UnionWith(SoundWords.Text(entity, SoundWords.SECOND_NOISE).Split(BETWEEN));
            }

            foreach (string name in names)
            {
                Ask(name);
            }
        }

        /// <summary>Empties a list and fills it with the packed sounds that have been read since.</summary>
        public void Tell(List<Sound> soon)
        {
            soon.Clear();
            lock (awaited)
            {
                if (awaited.Count == 0 || !store.IsReady)
                {
                    return;
                }

                foreach (string name in awaited)
                {
                    Sound sound = store.Get(name);
                    if (sound != null && !soon.Contains(sound))
                    {
                        soon.Add(sound);
                    }
                }

                awaited.Clear();
            }
        }
    }
}
