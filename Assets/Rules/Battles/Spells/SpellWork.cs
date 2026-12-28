using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Works out what comes of a spell. All of it has happened then, though nothing is shown yet but what it cost.
    /// </summary>
    internal sealed class SpellWork
    {
        private const string SAFE = "invulnerable", MAD = "nuts", ENSLAVED = "psyslave";

        private readonly Story story;
        private readonly Battle battle;
        private readonly IField field;
        private readonly IBlows blows;
        private readonly IFighterEffects effects;
        private readonly ISpells spells;
        private readonly EffectLoops loops;

        public SpellWork(
            Story story, Battle battle, IField field, IBlows blows, IFighterEffects effects, ISpells spells,
            EffectLoops loops)
        {
            this.story = story;
            this.battle = battle;
            this.field = field;
            this.blows = blows;
            this.effects = effects;
            this.spells = spells;
            this.loops = loops;
        }

        /// <returns>
        /// First the one at whom it is aimed, then the others whom it has reached, in their order. When it has missed
        /// the first one, he is alone, and it has cost nothing.
        /// </returns>
        public IReadOnlyList<SpellHit> Cast(Spell spell, Fighter by, Fighter at)
        {
            SpellHit first = PutOn(spell, by, at);
            var hits = new List<SpellHit> { first };
            if (first.HasMissed)
            {
                return hits;
            }

            // The bars show the cost at once, and the harm only with the numbers.
            by.Member.Nrg = Math.Max(0f, by.Member.Nrg - spell.Cost);
            battle.TellBars();
            DoHarm(first);

            Reach reach = field.ReachOf(first.Given);
            if (reach.Kind != ReachKind.One)
            {
                IReadOnlyList<Fighter> reached = field.ReachedBy(battle, reach, at.Spot, first.IsFriendly);
                foreach (Fighter other in reached.Where(one => one != at))
                {
                    SpellHit hit = PutOn(spell, by, other);
                    DoHarm(hit);
                    loops.Hide(other);
                    hits.Add(hit);
                }
            }

            return hits;
        }

        private SpellHit PutOn(Spell spell, Fighter by, Fighter on)
        {
            if (SpellFacts.Has(on, SAFE))
            {
                return new SpellHit(on);
            }

            bool isFriendly = on.Side == Side.Party && by.Side == Side.Party
                && !SpellFacts.Has(by, MAD) && !SpellFacts.Has(by, ENSLAVED);
            IReadOnlyList<Effect> given =
                spells.EffectsOn(spell, on.Record, isFriendly, blows.FactorOf(story, by));
            return new SpellHit(on, isFriendly, given, effects.Put(on, given, lasts: false));
        }

        // Also when it is 0: he loses what he has above his most then.
        private void DoHarm(SpellHit hit)
        {
            if (!hit.HasMissed && !hit.IsFriendly)
            {
                hit.Harm = (int)effects.HarmOf(hit.Done);
                blows.Hurt(hit.Who, hit.Harm);
            }
        }
    }
}
