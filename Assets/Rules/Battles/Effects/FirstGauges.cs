using System;
using Overdue.Chance;

namespace Overdue.Battles
{
    /// <summary>Gives everybody the gauge with which he begins, and the party its first bouge.</summary>
    internal sealed class FirstGauges
    {
        // How much of a whole gauge's time one of the party is ahead: at least, and as much more as chance says.
        private const float PARTY_AHEAD = 0.3f;
        private const float PARTY_BY_CHANCE = 0.5f;

        // The same for the last of the others. All of it is by chance.
        private const float LAST_BY_CHANCE = 0.33f;

        // Nobody of the party is ready at once.
        private const float MOST_OF_PARTY = 0.95f;
        private const float HUNDRED = 100f;

        private readonly FighterFilling filling;
        private readonly Dice dice;

        public FirstGauges(FighterFilling filling, Dice dice)
        {
            this.filling = filling;
            this.dice = dice;
        }

        public void Begin(Battle battle, Surprise surprise)
        {
            bool isFirst = true;
            Fighter last = null;
            foreach (Fighter fighter in battle.Fighters)
            {
                if (fighter.Side == Side.Party)
                {
                    BeginParty(fighter, isFirst ? surprise : Surprise.None);
                    isFirst = false;
                }
                else
                {
                    last = fighter;
                }
            }

            ThrowOthers(battle, last);
        }

        public void Join(Battle battle, Fighter newcomer)
        {
            bool isOfParty = newcomer.Side == Side.Party;
            if (isOfParty)
            {
                BeginParty(newcomer, Surprise.None);
                foreach (Fighter fighter in battle.Fighters)
                {
                    if (fighter.Side == Side.Party)
                    {
                        CutGauge(fighter);
                    }
                }
            }

            ThrowOthers(battle, isOfParty ? null : newcomer);
        }

        private static void CutGauge(Fighter fighter) => fighter.Gauge = Math.Min(MOST_OF_PARTY, fighter.Gauge);

        /// <param name="surprise">Whether it is he who surprises somebody or is surprised.</param>
        private void BeginParty(Fighter fighter, Surprise surprise)
        {
            fighter.Gauge = 0f;
            float most = fighter.Member.MostBouge;
            fighter.Member.Bouge = Math.Min(most, most * SumOf(fighter, EffectNames.START_BOUGE) / HUNDRED);
            if (surprise == Surprise.ByEnemies)
            {
                return;
            }

            float ahead = surprise == Surprise.ByParty ? 1f : PARTY_AHEAD + PARTY_BY_CHANCE * dice.Share();
            filling.LetGoBy(fighter, FighterFilling.WHOLE_GAUGE * ahead);
            CutGauge(fighter);
        }

        // For friends and enemies who are alive. One of them is ahead and gets something on top; null for nobody.
        private void ThrowOthers(Battle battle, Fighter ahead)
        {
            foreach (Fighter fighter in battle.Fighters)
            {
                if (fighter.Side != Side.Party && !fighter.IsDead)
                {
                    fighter.Gauge = dice.Share();
                }
            }

            if (ahead != null)
            {
                filling.LetGoBy(ahead, FighterFilling.WHOLE_GAUGE * LAST_BY_CHANCE * dice.Share());
            }
        }

        private static float SumOf(Fighter fighter, string effect)
        {
            float sum = 0f;
            foreach (EffectOn one in fighter.Effects)
            {
                if (one.Name == effect)
                {
                    sum += one.Amount;
                }
            }

            return sum;
        }
    }
}
