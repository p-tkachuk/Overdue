using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Looks for what is on a fighter.</summary>
    internal static class OnFighter
    {
        public static bool Has(Fighter fighter, string effect) => Find(fighter, effect) != null;

        /// <summary>The first effect of a name, whose amount counts; null for none.</summary>
        public static EffectOn Find(Fighter fighter, string effect)
        {
            IList<EffectOn> effects = fighter.Effects;
            for (int index = 0; index < effects.Count; index++)
            {
                if (effects[index].Name == effect)
                {
                    return effects[index];
                }
            }

            return null;
        }
    }
}
