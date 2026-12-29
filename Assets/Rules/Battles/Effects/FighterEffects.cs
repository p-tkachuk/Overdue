using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// What is on the fighters and how their gauges fill. All that it knows of a battle is in the battle's record.
    /// </summary>
    public sealed class FighterEffects : IFighterEffects
    {
        private readonly EffectNumbers numbers;
        private readonly EffectTimes times;
        private readonly EffectArrivals arrivals;
        private readonly EffectUses uses;
        private readonly FighterFilling filling;
        private readonly FirstGauges firstGauges;

        /// <param name="records">Is not asked for anything before it is needed.</param>
        public FighterEffects(IGameRecords records, IThings things, IMembers members, Dice dice)
        {
            numbers = new EffectNumbers(records);
            times = new EffectTimes(numbers);
            uses = new EffectUses(things);
            var figures = new FighterFigures(members);
            filling = new FighterFilling(figures);
            arrivals = new EffectArrivals(figures, filling, times, dice);
            firstGauges = new FirstGauges(filling, dice);
        }

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts)
        {
            var done = new List<Effect>();
            foreach (Effect effect in effects)
            {
                if (arrivals.Put(on, effect, lasts))
                {
                    done.Add(effect);
                }
            }

            return done;
        }

        public void TakeOff(Fighter from, string effect) => from.Remove(effect);

        public float HarmOf(IReadOnlyList<Effect> effects)
        {
            float harm = 0f;
            foreach (Effect effect in effects)
            {
                if (effect.Name == EffectNames.HARM)
                {
                    harm += effect.Amount;
                }
                else if (EffectKinds.IsStatus(effect.Name))
                {
                    harm += numbers.HarmOf(effect.Name, effect.Amount);
                }
            }

            return harm;
        }

        public bool IsOfUse(Fighter on, GameRecord thing) => uses.IsOfUse(on, thing);

        public void Begin(Battle battle, Surprise surprise) => firstGauges.Begin(battle, surprise);

        public void Join(Battle battle, Fighter newcomer) => firstGauges.Join(battle, newcomer);

        public void LimitBouge(Battle battle) => FighterFilling.LimitBouge(battle);

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks)
        {
            filling.Advance(battle, seconds);
            times.Advance(battle, seconds, ticks);
        }

        public void MakeReady(Fighter fighter) => fighter.Gauge = 1f;

        public void GoAgain(Fighter fighter) => filling.LetGoBy(fighter, FighterFilling.WHOLE_GAUGE);
    }
}
