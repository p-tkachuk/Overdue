using System;
using System.Collections.Generic;
using Overdue.Chance;

namespace Overdue.Battles
{
    /// <summary>Chooses for those whom the player does not command, by the rules of their tactics.</summary>
    public sealed class Tactician : ITactician
    {
        private readonly TacticConditions conditions;
        private readonly TacticMoves moves;
        private readonly TacticAims aims;
        private readonly CoverSearch cover;

        /// <param name="field">Knows the ways and the lines between the spots.</param>
        /// <param name="numbers">Gives a number of the dialogs by its name.</param>
        /// <param name="dice">Thrown for who is meant, and for the side of somebody who has lost his mind.</param>
        /// <param name="share">Gives a number from 0 up to and without 1, with which a move is drawn.</param>
        public Tactician(IField field, Func<string, double> numbers, Dice dice, Func<float> share)
        {
            var sides = new BattleSides(dice);
            cover = new CoverSearch(field, sides);
            conditions = new TacticConditions(sides, cover, numbers);
            moves = new TacticMoves(share);
            aims = new TacticAims(field, sides, numbers, dice);
        }

        public IReadOnlyList<Move> Choose(Battle battle, Fighter who, Tactics tactics)
        {
            Rule rule = FindRule(battle, who, tactics.Rules);
            return rule == null ? Array.Empty<Move>() : moves.Of(rule);
        }

        public Spot Find(Battle battle, Fighter who, Aim aim) => aims.Find(battle, who, aim);

        public Spot FindCover(Battle battle, Fighter who) => cover.Find(battle, who);

        // The first with moves that holds, and whose outer ones do; null for none.
        private Rule FindRule(Battle battle, Fighter who, IReadOnlyList<Rule> rules)
        {
            foreach (Rule rule in rules)
            {
                if (conditions.Hold(battle, who, rule))
                {
                    Rule found = rule.Moves.Count > 0 ? rule : FindRule(battle, who, rule.Inner);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }
    }
}
