namespace Overdue.Battles
{
    /// <summary>Says of effects by their names what they are.</summary>
    internal static class EffectKinds
    {
        /// <summary>Whether it is one of the eight statuses.</summary>
        public static bool IsStatus(string effect) => GuardOf(effect) != null;

        /// <summary>
        /// What keeps a status off together with others of its kind; null for an effect that is no status.
        /// </summary>
        public static string GuardOf(string effect)
        {
            switch (effect)
            {
                case EffectNames.SLOW:
                case EffectNames.POISON:
                case EffectNames.FREEZE:
                case EffectNames.BURN:
                    return EffectNames.PROTECTS_BODY;
                case EffectNames.BANE:
                case EffectNames.WINKY:
                case EffectNames.NUTS:
                case EffectNames.PSYSLAVE:
                    return EffectNames.PROTECTS_MIND;
                default:
                    return null;
            }
        }

        /// <summary>Whether it is on somebody for a while only, unless it lasts.</summary>
        public static bool HasTime(string effect)
        {
            switch (effect)
            {
                case EffectNames.SLOW:
                case EffectNames.POISON:
                case EffectNames.FREEZE:
                case EffectNames.BURN:
                case EffectNames.BANE:
                case EffectNames.WINKY:
                case EffectNames.NUTS:
                case EffectNames.PSYSLAVE:
                case EffectNames.COLOR_STUN:
                case EffectNames.FATIMA_SCREEN:
                case EffectNames.MYSTIC_SPHERE:
                case EffectNames.FIRE_FURY:
                case EffectNames.STEALTH:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether it does harm again and again.</summary>
        public static bool Works(string effect) => effect == EffectNames.POISON || effect == EffectNames.BURN;

        /// <summary>Whether it takes somebody's will, so that he does not act or not as he wants.</summary>
        public static bool TakesWill(string effect) =>
            effect == EffectNames.FREEZE || effect == EffectNames.NUTS || effect == EffectNames.PSYSLAVE;

        /// <summary>The status that a cure takes away; null for an effect that is no cure.</summary>
        public static string CuredBy(string effect)
        {
            switch (effect)
            {
                case "haste":
                    return EffectNames.SLOW;
                case "cure_poison":
                    return EffectNames.POISON;
                case "extinguish":
                    return EffectNames.BURN;
                case "unfreeze":
                    return EffectNames.FREEZE;
                case "unwinky":
                    return EffectNames.WINKY;
                case "unnuts":
                    return EffectNames.NUTS;
                case "psyfree":
                    return EffectNames.PSYSLAVE;
                default:
                    return null;
            }
        }

        /// <summary>Whether it only says how a blow or a skill goes. Such a one is never on anybody.</summary>
        public static bool IsForBlows(string effect)
        {
            switch (effect)
            {
                case "taunt":
                case "sphere":
                case "radial":
                case "safe":
                case "safemonsters":
                case "party":
                case "color_stun_attack":
                case "tohit":
                case "nevermiss":
                case "nodamage":
                    return true;
                default:
                    return false;
            }
        }
    }
}
