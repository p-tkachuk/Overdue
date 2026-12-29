using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Stands in for what is on the fighters: whatever is put on somebody is there.</summary>
    internal sealed class StageEffects : IFighterEffects
    {
        /// <summary>What was asked, such as "put color_stun,burn" or "off color_stun".</summary>
        public List<string> Asked { get; } = new List<string>();

        public IReadOnlyList<Effect> Put(Fighter on, IReadOnlyList<Effect> effects, bool lasts)
        {
            Asked.Add((lasts ? "put for good " : "put ") + string.Join(",", effects.Select(one => one.Name)));
            foreach (Effect effect in effects)
            {
                on.Effects.Add(new EffectOn(effect.Name, effect.Amount, lasts));
            }

            return effects;
        }

        public void TakeOff(Fighter from, string effect)
        {
            Asked.Add("off " + effect);
            foreach (EffectOn one in from.Effects.Where(one => one.Name == effect).ToArray())
            {
                from.Effects.Remove(one);
            }
        }

        public float HarmOf(IReadOnlyList<Effect> effects) => throw new NotSupportedException();

        public bool IsOfUse(Fighter on, GameRecord thing) => throw new NotSupportedException();

        public void Begin(Battle battle, Surprise surprise) => throw new NotSupportedException();

        public void Join(Battle battle, Fighter newcomer) => throw new NotSupportedException();

        public void LimitBouge(Battle battle) => throw new NotSupportedException();

        public void Advance(Battle battle, float seconds, IList<EffectTick> ticks) =>
            throw new NotSupportedException();

        public void MakeReady(Fighter fighter) => throw new NotSupportedException();

        public void GoAgain(Fighter fighter) => throw new NotSupportedException();
    }
}
