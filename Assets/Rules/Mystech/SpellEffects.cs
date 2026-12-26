using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Chance;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Mystech
{
    /// <summary>What spells put on somebody whom they hit.</summary>
    internal sealed class SpellEffects
    {
        // By how much chance can raise an amount.
        private const double MOST_MORE = 0.15;

        private const string HURT = "hurt_mystech";

        private const string WILD_HARM = "bane";
        private const float WILD_AMOUNT = 9999f;

        // The two by which a battle finds out who else is hit.
        private const string SPHERE = "sphere";
        private const float SPHERE_AMOUNT = 2000f;
        private const string SAFE = "safe";
        private const float SAFE_AMOUNT = 1f;

        // By the kind of the spell.
        private static readonly (string Harm, string Cure)[] NAMES =
        {
            ("burn", "extinguish"), ("nuts", "unnuts"), ("poison", "cure_poison"), ("freeze", "unfreeze"),
            ("slow", "haste"), ("winky", "unwinky"), ("bane", "boon"), ("psyslave", "psyfree"),
        };

        private readonly SpellGrades grades;
        private readonly SpellColours colours;
        private readonly Dice dice;

        public SpellEffects(SpellGrades grades, SpellColours colours, Dice dice)
        {
            this.grades = grades;
            this.colours = colours;
            this.dice = dice;
        }

        /// <param name="target">Null for no record.</param>
        public IReadOnlyList<Effect> On(Spell spell, GameRecord target, bool isFriend, float factor)
        {
            var effects = new List<Effect>();
            if (spell.Kind >= 0 && spell.Kind < NAMES.Length)
            {
                (string harm, string cure) = NAMES[spell.Kind];
                effects.Add(new Effect(isFriend ? cure : harm, AmountOn(spell, target, factor)));
            }
            else if (spell.Kind == Bug.WILD && !isFriend)
            {
                effects.Add(new Effect(WILD_HARM, WILD_AMOUNT));
            }

            if (spell.KindsOnNodes.Contains(Bug.WILD))
            {
                effects.Add(new Effect(SPHERE, SPHERE_AMOUNT));
                effects.Add(new Effect(SAFE, SAFE_AMOUNT));
            }

            return effects;
        }

        private float AmountOn(Spell spell, GameRecord target, float factor)
        {
            double amount = grades.AmountOf(spell.Strength) * (1.0 + MOST_MORE * dice.Share())
                * colours.MultiplierOf(SpellColours.Of(target), spell.Kind) * factor
                * (target?.Number(HURT, 1f) ?? 1f);
            return (float)Math.Round(amount);
        }
    }
}
