namespace Overdue.Battles
{
    /// <summary>What is on a fighter now that has a say in how his gauge, his health and his bouge fill.</summary>
    internal readonly struct FillingState
    {
        private FillingState(
            bool isFrozen, bool isStunned, bool isSlow, bool isWinky, bool isHealing, float healing, float moreBouge)
        {
            IsFrozen = isFrozen;
            IsStunned = isStunned;
            IsSlow = isSlow;
            IsWinky = isWinky;
            IsHealing = isHealing;
            Healing = healing;
            MoreBouge = moreBouge;
        }

        public bool IsFrozen { get; }

        public bool IsStunned { get; }

        public bool IsSlow { get; }

        public bool IsWinky { get; }

        /// <summary>Whether something on him gives him health, however little.</summary>
        public bool IsHealing { get; }

        /// <summary>The health that he gets in a second.</summary>
        public float Healing { get; }

        /// <summary>By how many hundredths his bouge fills faster than that of others.</summary>
        public float MoreBouge { get; }

        // In one walk through the effects, as this is asked for everybody in every frame.
        public static FillingState Of(Fighter fighter)
        {
            bool isFrozen = false;
            bool isStunned = false;
            bool isSlow = false;
            bool isWinky = false;
            bool isHealing = false;
            float healing = 0f;
            float moreBouge = 0f;
            for (int index = 0; index < fighter.Effects.Count; index++)
            {
                EffectOn effect = fighter.Effects[index];
                switch (effect.Name)
                {
                    case EffectNames.FREEZE:
                        isFrozen = true;
                        break;
                    case EffectNames.COLOR_STUN:
                        isStunned = true;
                        break;
                    case EffectNames.SLOW:
                        isSlow = true;
                        break;
                    case EffectNames.WINKY:
                        isWinky = true;
                        break;
                    case EffectNames.REGENERATE:
                        isHealing = true;
                        healing += effect.Amount;
                        break;
                    case EffectNames.ADD_BOUGE:
                        moreBouge += effect.Amount;
                        break;
                }
            }

            return new FillingState(isFrozen, isStunned, isSlow, isWinky, isHealing, healing, moreBouge);
        }
    }
}
