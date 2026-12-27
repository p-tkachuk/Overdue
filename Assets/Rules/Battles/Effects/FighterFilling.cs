using System;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Fills the gauges, the health and the bouge of fighters as time goes by.</summary>
    internal sealed class FighterFilling
    {
        /// <summary>The seconds in which a gauge fills for one with no Speed.</summary>
        public const float WHOLE_GAUGE = 8f;

        private const float SLOWED = 0.5f;
        private const float HUNDRED = 100f;

        // The bouge that comes in a second.
        private const float BOUGE = 1.6f;
        private const float BOUGE_FOR_LEVEL = 0.032f;

        private readonly FighterFigures figures;
        private readonly GaugeJerks jerks = new GaugeJerks();

        public FighterFilling(FighterFigures figures)
        {
            this.figures = figures;
        }

        /// <summary>
        /// Some of the battle's time goes by for everybody in it. The dead get nothing, but what they have missed as
        /// soon as they are alive again.
        /// </summary>
        public void Advance(Battle battle, float seconds)
        {
            float jerkySeconds = jerks.GoOn(seconds);
            bool isHealing = false;
            for (int index = 0; index < battle.Fighters.Count; index++)
            {
                Fighter fighter = battle.Fighters[index];
                if (fighter.IsDead)
                {
                    fighter.SecondsDead += seconds;
                    continue;
                }

                FillingState state = FillingState.Of(fighter);
                FillGauge(fighter, state, fighter.SecondsDead + (state.IsWinky ? jerkySeconds : seconds));
                FillOthers(fighter, state, fighter.SecondsDead + seconds);
                fighter.SecondsDead = 0f;
                isHealing |= state.IsHealing;
            }

            if (isHealing)
            {
                battle.TellBars();
            }
        }

        /// <summary>Some seconds go by at once for somebody who is alive.</summary>
        public void LetGoBy(Fighter fighter, float seconds)
        {
            FillingState state = FillingState.Of(fighter);
            FillGauge(fighter, state, seconds);
            FillOthers(fighter, state, seconds);
        }

        /// <summary>Takes from a gauge what some seconds fill, but not more than is in it.</summary>
        public void SetBack(Fighter fighter, float seconds)
        {
            FillingState state = FillingState.Of(fighter);
            if (!state.IsFrozen && !state.IsStunned)
            {
                fighter.Gauge = Math.Max(0f, fighter.Gauge - seconds * GaugeInSecond(fighter, state));
            }
        }

        private void FillGauge(Fighter fighter, in FillingState state, float seconds)
        {
            if (state.IsFrozen)
            {
                fighter.Gauge = 0f;
            }
            else if (!state.IsStunned && fighter.Gauge < 1f)
            {
                fighter.Gauge = Math.Clamp(fighter.Gauge + seconds * GaugeInSecond(fighter, state), 0f, 1f);
            }
        }

        private float GaugeInSecond(Fighter fighter, in FillingState state) =>
            (1f + figures.Of(fighter).Speed / HUNDRED) / WHOLE_GAUGE * (state.IsSlow ? SLOWED : 1f);

        private static void FillOthers(Fighter fighter, in FillingState state, float seconds)
        {
            if (state.IsFrozen)
            {
                return;
            }

            Member member = fighter.Member;
            if (state.IsHealing)
            {
                member.Health = Limited.Raise(member.Health, state.Healing * seconds, member.MostHealth);
            }

            if (fighter.Side == Side.Party)
            {
                float inSecond = (BOUGE + BOUGE_FOR_LEVEL * member.Level) * (HUNDRED + state.MoreBouge) / HUNDRED;
                member.Bouge = Limited.Raise(member.Bouge, inSecond * seconds, member.MostBouge);
            }
        }
    }
}
