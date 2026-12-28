using System;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// The course of one battle, as the other pieces have it. Each question goes to who answers it: what is about turns
    /// to <see cref="ITurns"/>, the rest to the steps of this battle. When it has ended, only entries are still run.
    /// </summary>
    internal sealed class CourseOfBattle : ICourse
    {
        private readonly CourseFacts facts;
        private readonly BeginningOfBattle beginning;
        private readonly OpeningEnd opening;
        private readonly EndOfBattle end;
        private readonly Newcomers newcomers;
        private readonly PartySwap swap;

        /// <param name="over">Is run once, when the battle is over and another one can begin.</param>
        public CourseOfBattle(
            Battle battle, CourseNeighbours neighbours, TakenFromLevel taken, Surprise surprise, Action over)
        {
            facts = new CourseFacts(battle, neighbours, taken, this);
            beginning = new BeginningOfBattle(facts);
            var tracks = new TracksOfBattle(facts);
            opening = new OpeningEnd(facts, tracks, surprise);
            end = new EndOfBattle(facts, tracks, over);
            newcomers = new Newcomers(facts);
            swap = new PartySwap(facts);
        }

        public Battle Battle => facts.Battle;

        private ITurns Turns => facts.Pieces.Turns;

        public void Begin() => beginning.Begin();

        /// <summary>The level is left, and nobody has won.</summary>
        public void BreakOff() => end.BreakOff();

        public bool CanChoose(Fighter who) => !facts.HasEnded && Turns.CanChoose(who);

        public void ChooseFor(Fighter who)
        {
            if (!facts.HasEnded)
            {
                Turns.ChooseFor(who);
            }
        }

        public void Choose(Turn turn)
        {
            if (!facts.HasEnded)
            {
                Turns.Choose(turn);
            }
        }

        public void EndOpening()
        {
            if (Battle.Phase == Phase.Opening)
            {
                opening.End();
            }
        }

        public void EndStep()
        {
            if (!facts.HasEnded)
            {
                Turns.EndStep();
            }
        }

        public void EndTurn()
        {
            if (!facts.HasEnded)
            {
                Turns.EndTurn();
            }
        }

        public void End(Outcome outcome)
        {
            if (!facts.HasEnded)
            {
                end.End(outcome);
            }
        }

        public void GiveVictory()
        {
            if (!facts.HasEnded)
            {
                end.GiveVictory();
            }
        }

        public Fighter Bring(GameRecord record, string spot, string script, Action then) =>
            newcomers.Bring(record, spot, script, then);

        public void Exchange(Spot one, Spot other)
        {
            if (!facts.HasEnded)
            {
                Turns.Exchange(one, other);
            }
        }

        public void Remove(Fighter who)
        {
            if (!facts.HasEnded)
            {
                Turns.Remove(who);
            }
        }

        public void Swap(string who, string with)
        {
            if (Battle.Phase == Phase.Fighting)
            {
                swap.Swap(who, with);
            }
        }

        public void Tell(Block block, string key) => Turns.Tell(block, key);
    }
}
