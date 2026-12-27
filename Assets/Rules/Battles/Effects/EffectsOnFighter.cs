using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Looks into what is on a fighter.</summary>
    internal static class EffectsOnFighter
    {
        /// <summary>Whether an effect is on him, whatever its amount.</summary>
        public static bool Has(this Fighter fighter, string effect)
        {
            IList<EffectOn> effects = fighter.Effects;
            for (int index = 0; index < effects.Count; index++)
            {
                if (effects[index].Name == effect)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes away all of a name.</summary>
        /// <param name="isOnlyPassing">Whether those stay that last.</param>
        /// <returns>Whether there was one.</returns>
        public static bool Remove(this Fighter fighter, string effect, bool isOnlyPassing = false)
        {
            bool isRemoved = false;
            for (int index = fighter.Effects.Count - 1; index >= 0; index--)
            {
                EffectOn one = fighter.Effects[index];
                if (one.Name == effect && !(isOnlyPassing && one.Lasts))
                {
                    fighter.Effects.RemoveAt(index);
                    isRemoved = true;
                }
            }

            return isRemoved;
        }
    }
}
