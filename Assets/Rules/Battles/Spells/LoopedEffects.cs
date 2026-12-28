using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>Knows which effects can be seen all the time, and which of several is.</summary>
    internal sealed class LoopedEffects
    {
        private const string SLOW = "slow", FIRE = "firefury", STEALTH = "stealth";

        // The highest one first. Stealth is as high as the last one.
        private readonly string[] order =
        {
            "burn", "poison", "bane", "psyslave", "nuts", "freeze", "winky", SLOW, FIRE,
        };

        // Those without a look that pass by themselves as well.
        private readonly string[] othersThatPass = { "color_stun", "fatimascreen", "myssphere" };

        /// <summary>The one that is seen of all that are on somebody.</summary>
        /// <returns>
        /// Null for none. That one has slowed down is not seen by itself, but it hides what is lower.
        /// </returns>
        public string Highest(IList<EffectOn> effects)
        {
            string highest = null;
            int best = order.Length;
            bool isSeen = false;
            foreach (EffectOn one in effects)
            {
                int place = Place(one.Name);
                isSeen |= place >= 0 && one.Name != SLOW;
                if (place >= 0 && place < best)
                {
                    highest = one.Name;
                    best = place;
                }
            }

            return isSeen ? highest : null;
        }

        /// <summary>Whether it is there for a time only, and what is seen of somebody ends when it runs out.</summary>
        public bool Passes(EffectOn effect) =>
            !effect.Lasts && (Place(effect.Name) >= 0 || othersThatPass.Contains(effect.Name));

        // Below 0 for one that is never seen.
        private int Place(string effect) => Array.IndexOf(order, effect == STEALTH ? FIRE : effect);
    }
}
