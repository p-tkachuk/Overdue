namespace Overdue.Battles
{
    /// <summary>Says what keeps the statuses off somebody.</summary>
    internal static class EffectGuards
    {
        /// <summary>Whether a status can do nothing to him.</summary>
        public static bool KeepOff(Fighter fighter, string status) =>
            KeepAllOff(fighter) || KeepThisOff(fighter, status);

        /// <summary>Whether something is on him that keeps all of them off.</summary>
        public static bool KeepAllOff(Fighter fighter) =>
            fighter.Has(EffectNames.MYSTIC_SPHERE) || fighter.Has(EffectNames.PROTECTS_FROM_STATUSES);

        /// <summary>Whether something is on him that is meant for this one, or for all of its kind.</summary>
        public static bool KeepThisOff(Fighter fighter, string status) =>
            fighter.Has(EffectKinds.GuardOf(status)) || fighter.Has(EffectNames.PROTECTION + status);
    }
}
