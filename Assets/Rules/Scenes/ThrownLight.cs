using System.Collections.Generic;
using Overdue.Maps;

namespace Overdue.Scenes
{
    /// <summary>
    /// One light in the level's list that is another one in each frame. The others in the list may come and go.
    /// </summary>
    internal sealed class ThrownLight
    {
        private readonly IList<Glow> glows;
        private Glow thrown;
        private bool isThrown;

        public ThrownLight(IList<Glow> glows)
        {
            this.glows = glows;
        }

        /// <summary>It is like this now.</summary>
        public void Throw(in Glow glow)
        {
            int at = Find();
            if (at >= 0)
            {
                glows[at] = glow;
            }
            else
            {
                glows.Add(glow);
            }

            thrown = glow;
            isThrown = true;
        }

        public void End()
        {
            int at = Find();
            if (at >= 0)
            {
                glows.RemoveAt(at);
            }

            isThrown = false;
        }

        // It has no name in the list, but whichever is just like it will do.
        private int Find()
        {
            for (int at = isThrown ? glows.Count - 1 : -1; at >= 0; at--)
            {
                Glow glow = glows[at];
                if (glow.Place == thrown.Place && glow.Reach == thrown.Reach && glow.Color == thrown.Color)
                {
                    return at;
                }
            }

            return -1;
        }
    }
}
