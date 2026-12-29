using System;
using System.Collections.Generic;

namespace Overdue.Scenes
{
    /// <summary>Which script follows which, by their names in any case.</summary>
    internal sealed class Chains
    {
        private readonly Dictionary<string, string> next =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Has each script in a text follow the one before it.</summary>
        /// <param name="text">What <see cref="SceneNames.In"/> reads.</param>
        public void Add(string text)
        {
            string before = null;
            foreach (string name in SceneNames.In(text))
            {
                if (before != null)
                {
                    next[before] = name;
                }

                before = name;
            }
        }

        public bool TryFind(string name, out string follower) => next.TryGetValue(name, out follower);
    }
}
