using System;
using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>What tactics do to somebody without a blow: no script shows it, and its number rises at once.</summary>
    internal sealed class EffectDeeds
    {
        private const string HARM = "hp", HEALING = "add_hp";

        private readonly Battle battle;
        private readonly IThings things;
        private readonly IFighterEffects effects;
        private readonly DeedNumbers numbers;

        public EffectDeeds(Battle battle, IThings things, IFighterEffects effects, DeedNumbers numbers)
        {
            this.battle = battle;
            this.things = things;
            this.effects = effects;
            this.numbers = numbers;
        }

        /// <summary>Lets effects work on somebody.</summary>
        /// <param name="on">Dead or alive. Nothing happens for null.</param>
        public void PutOn(Fighter on, string text)
        {
            if (on == null)
            {
                return;
            }

            IReadOnlyList<Effect> all = things.Effects(text);
            int harm = HarmOf(all);
            if (harm != 0)
            {
                // Before they work: what it says of his health is from before, too.
                RisingKind kind = harm < 0 ? RisingKind.Help : RisingKind.Harm;
                battle.Rising.Add(new Rising(on, numbers.Harm(on, Math.Abs(harm)), kind));
            }

            effects.Put(on, all, lasts: false);
            battle.TellBars();
        }

        /// <summary>He has another turn at once.</summary>
        public void GoAgain(Fighter who) => effects.GoAgain(who);

        // Below 0 for what does more good than harm. A fraction is lost at each effect and not only in the end.
        private static int HarmOf(IReadOnlyList<Effect> all)
        {
            int harm = 0;
            foreach (Effect effect in all)
            {
                harm = effect.Name switch
                {
                    HARM => (int)(harm + effect.Amount),
                    HEALING => (int)(harm - effect.Amount),
                    _ => harm,
                };
            }

            return harm;
        }
    }
}
