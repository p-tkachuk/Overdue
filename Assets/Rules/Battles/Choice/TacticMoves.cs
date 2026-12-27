using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>Which moves of a rule are made: those without a share, and one that is drawn of the others.</summary>
    internal sealed class TacticMoves
    {
        private readonly Func<float> share;

        public TacticMoves(Func<float> share)
        {
            this.share = share;
        }

        /// <summary>The one that is drawn has the place of the first with a share.</summary>
        public IReadOnlyList<Move> Of(Rule rule)
        {
            List<Move> shared = rule.Moves.Where(HasShare).ToList();
            if (shared.Count == 0)
            {
                return rule.Moves;
            }

            List<Move> made = rule.Moves.Where(move => !HasShare(move)).ToList();
            made.Insert(rule.Moves.TakeWhile(move => !HasShare(move)).Count(), Draw(shared));
            return made;
        }

        private static bool HasShare(Move move) => move.Share != 0;

        // With four and more the odds are not those that the shares say, as the bounds are added up and not the shares.
        // The game does it like that.
        private Move Draw(IReadOnlyList<Move> shared)
        {
            double all = shared.Sum(move => move.Share);
            double drawn = share();
            double sumOfBounds = 0.0;
            foreach (Move move in shared)
            {
                double bound = move.Share / all + sumOfBounds;
                if (bound > drawn)
                {
                    return move;
                }

                sumOfBounds += bound;
            }

            // Its bound is 1, but for what is lost in rounding.
            return shared[shared.Count - 1];
        }
    }
}
