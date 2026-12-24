using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>The glows of a level at one moment.</summary>
    internal sealed class GlowList
    {
        private readonly List<Glow> glows = new List<Glow>();

        public int Count => glows.Count;

        public Glow this[int index] => glows[index];

        /// <summary>Takes the glows as they are now, in place of those before.</summary>
        public void Take(IList<Glow> now)
        {
            glows.Clear();
            for (int index = 0; index < now.Count; index++)
            {
                glows.Add(now[index]);
            }
        }

        /// <summary>How many glows are here that are the same as this one.</summary>
        public int CountOf(Glow glow)
        {
            int count = 0;
            for (int index = 0; index < glows.Count; index++)
            {
                Glow other = glows[index];
                if (other.Place == glow.Place && other.Reach == glow.Reach && other.Color == glow.Color)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
