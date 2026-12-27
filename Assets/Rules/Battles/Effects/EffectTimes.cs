using System;
using System.Collections.Generic;

namespace Overdue.Battles
{
    /// <summary>Lets the time of passing effects run down, and has them work and go when it is time.</summary>
    internal sealed class EffectTimes
    {
        // What has less left than this, in seconds, is over. Rounding loses less, so nothing is a frame late by it.
        private const float AS_GOOD_AS_OVER = 0.001f;

        // Less harm than this is not worth showing.
        private const float SHOWN_HARM = 0.01f;

        private readonly EffectNumbers numbers;

        // The seconds between two workings, asked for once in each call.
        private float period;

        public EffectTimes(EffectNumbers numbers)
        {
            this.numbers = numbers;
        }

        /// <summary>Gives an effect that is put on somebody its whole time.</summary>
        public void Start(EffectOn effect)
        {
            effect.Left = numbers.SecondsOf(effect.Name);
            if (EffectKinds.Works(effect.Name))
            {
                effect.UntilNext = numbers.Period;
            }
        }

        /// <summary>
        /// Some of the battle's time goes by for all effects in it. Once those of a fighter have done something that is
        /// to be shown, only their time runs down for the fighters behind him, and what is due waits for the next call.
        /// </summary>
        /// <param name="ticks">Gets what is to be shown.</param>
        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks)
        {
            period = numbers.Period;
            int before = ticks.Count;
            for (int index = 0; index < battle.Fighters.Count; index++)
            {
                Fighter fighter = battle.Fighters[index];
                if (ticks.Count > before)
                {
                    RunDown(fighter, seconds);
                }
                else if (fighter.IsDead)
                {
                    RemovePassing(fighter);
                }
                else
                {
                    Work(fighter, seconds, ticks);
                }
            }
        }

        private static bool IsPassing(EffectOn effect) => !effect.Lasts && EffectKinds.HasTime(effect.Name);

        private static void RemovePassing(Fighter fighter)
        {
            for (int index = fighter.Effects.Count - 1; index >= 0; index--)
            {
                if (IsPassing(fighter.Effects[index]))
                {
                    fighter.Effects.RemoveAt(index);
                }
            }
        }

        private void RunDown(Fighter fighter, float seconds)
        {
            for (int index = 0; index < fighter.Effects.Count; index++)
            {
                if (IsPassing(fighter.Effects[index]))
                {
                    RunDown(fighter.Effects[index], seconds);
                }
            }
        }

        private void Work(Fighter fighter, float seconds, IList<EffectTick> ticks)
        {
            int index = 0;
            while (index < fighter.Effects.Count)
            {
                EffectOn effect = fighter.Effects[index];
                if (IsPassing(effect))
                {
                    if (IsOver(effect))
                    {
                        fighter.Effects.RemoveAt(index);
                        continue;
                    }

                    RunDown(effect, seconds);
                    while (!fighter.IsDead && IsDue(effect))
                    {
                        Harm(fighter, effect, ticks);
                        effect.UntilNext += period;
                    }
                }

                index++;
            }
        }

        private void Harm(Fighter fighter, EffectOn effect, IList<EffectTick> ticks)
        {
            float harm = numbers.HarmOf(effect.Name, effect.Amount);
            fighter.Member.Health = Limited.Lower(fighter.Member.Health, harm);
            if (harm >= SHOWN_HARM)
            {
                ticks.Add(new EffectTick(fighter, effect.Name, (int)harm));
            }
        }

        // The time to the next working is always worked out from what is left in all. If both ran down by themselves,
        // rounding could part them, and the last working would come after the end.
        private void RunDown(EffectOn effect, float seconds)
        {
            if (!EffectKinds.Works(effect.Name))
            {
                effect.Left -= seconds;
                return;
            }

            float afterNext = WorkingsAfterNext(effect) * period;
            effect.Left -= seconds;
            effect.UntilNext = effect.Left - afterNext;
        }

        // Whether its time had run out before this call, and it has done all its work.
        private bool IsOver(EffectOn effect) => effect.Left <= AS_GOOD_AS_OVER && !IsWorkLeft(effect);

        private bool IsDue(EffectOn effect) => IsWorkLeft(effect) && effect.UntilNext <= AS_GOOD_AS_OVER;

        private bool IsWorkLeft(EffectOn effect) => EffectKinds.Works(effect.Name) && WorkingsAfterNext(effect) >= 0;

        // Below 0 once it has worked for the last time. Its whole time is so many periods, without a rest.
        private int WorkingsAfterNext(EffectOn effect) =>
            (int)Math.Round((effect.Left - effect.UntilNext) / period);
    }
}
