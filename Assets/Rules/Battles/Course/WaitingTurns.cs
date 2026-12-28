using System;
using System.Collections.Generic;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The turns that wait for their time, and those of them that are off.</summary>
    internal sealed class WaitingTurns
    {
        private readonly CourseState state;
        private readonly IFighterEffects effects;

        public WaitingTurns(CourseState state, IFighterEffects effects)
        {
            this.state = state;
            this.effects = effects;
        }

        /// <summary>A turn waits behind all others, and the gauge of who has it is empty.</summary>
        public void Add(Turn turn)
        {
            turn.Who.Gauge = 0f;
            state.Battle.Waiting.Add(turn);
        }

        /// <summary>Takes out the one whose time has come.</summary>
        public bool TryTake(out Turn turn)
        {
            IList<Turn> waiting = state.Battle.Waiting;
            turn = waiting.Count > 0 ? waiting[0] : null;
            if (turn == null)
            {
                return false;
            }

            waiting.RemoveAt(0);
            return true;
        }

        /// <summary>
        /// The turns of somebody and those aimed at him are off. Who had aimed one at him is ready again, be it he
        /// himself.
        /// </summary>
        public void Drop(Fighter who)
        {
            Drop(turn => turn.At == who);
            RemoveAll(turn => turn.Who == who);
        }

        /// <summary>Those that go to a spot are off, and who has lost one is ready again.</summary>
        public void Drop(Spot spot) => Drop(turn => turn.To == spot);

        /// <summary>The same for those that would use a thing of this name.</summary>
        public void DropItem(GameRecord item) => Drop(turn => turn.Deed == Deed.Item
            && string.Equals(turn.Record.Name, item.Name, StringComparison.OrdinalIgnoreCase));

        private void Drop(Predicate<Turn> isOff)
        {
            foreach (Turn turn in RemoveAll(isOff))
            {
                effects.MakeReady(turn.Who);
            }
        }

        /// <returns>Those that were taken out, in their order.</returns>
        private IReadOnlyList<Turn> RemoveAll(Predicate<Turn> isOff)
        {
            IList<Turn> waiting = state.Battle.Waiting;
            var removed = new List<Turn>();
            for (int at = 0; at < waiting.Count;)
            {
                if (isOff(waiting[at]))
                {
                    removed.Add(waiting[at]);
                    waiting.RemoveAt(at);
                }
                else
                {
                    at++;
                }
            }

            return removed;
        }
    }
}
