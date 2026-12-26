using System;
using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// All that goes over in a level. Its time goes by the level's ticks, as that of scripts does: what they do in the
    /// very tick in which something is over comes after that.
    /// </summary>
    internal sealed class Fades
    {
        // A time as short as this part of a tick is a matter of rounding. 0.3 seconds are three ticks and no more.
        private const int PLACES = 3;

        private readonly List<Fade> all = new List<Fade>();
        private readonly Level level;
        private readonly Clock clock;

        public Fades(Level level, Clock clock)
        {
            this.level = level;
            this.clock = clock;
        }

        /// <summary>Begins one. It takes the place of one of the same kind.</summary>
        /// <param name="isAtOnce">Whether nobody sees how it goes over, and it is at its end already.</param>
        public void Begin<T>(T fade, float seconds, bool isAtOnce) where T : Fade
        {
            Drop<T>(fade.Whose);
            fade.Begun = level.Ticks;
            fade.Length = Math.Round(seconds / (double)Clock.TICK, PLACES);
            if (!isAtOnce && fade.Length > 0.0)
            {
                all.Add(fade);
            }
            else
            {
                fade.End();
            }
        }

        public bool Has<T>(Entity whose) where T : Fade => Find<T>(whose) >= 0;

        /// <summary>Breaks off the one of a kind that somebody has, if there is one.</summary>
        public void Drop<T>(Entity whose) where T : Fade
        {
            int at = Find<T>(whose);
            if (at >= 0)
            {
                all[at].Drop();
                all.RemoveAt(at);
            }
        }

        /// <summary>All are at their end at once.</summary>
        public void EndAll()
        {
            foreach (Fade fade in all)
            {
                fade.End();
            }

            all.Clear();
        }

        /// <summary>A tick begins. Those that are over in it are at their end before anything else happens.</summary>
        public void Tick()
        {
            for (int at = all.Count - 1; at >= 0; at--)
            {
                if (all[at].ShareAt(level.Ticks) >= 1.0)
                {
                    all[at].End();
                    all.RemoveAt(at);
                }
            }
        }

        public void Show()
        {
            double now = level.Ticks + (double)clock.Share;
            for (int at = all.Count - 1; at >= 0; at--)
            {
                Fade fade = all[at];
                double share = fade.ShareAt(now);
                if (share < 1.0 && level.Has(fade.Whose))
                {
                    fade.Show((float)share);
                    continue;
                }

                if (share < 1.0)
                {
                    fade.Drop();
                }
                else
                {
                    fade.End();
                }

                all.RemoveAt(at);
            }
        }

        private int Find<T>(Entity whose) where T : Fade
        {
            for (int at = 0; at < all.Count; at++)
            {
                if (all[at].Whose == whose && all[at] is T)
                {
                    return at;
                }
            }

            return -1;
        }
    }
}
