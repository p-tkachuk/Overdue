using System;
using System.Linq;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>One of the party leaves the battle and the party, and somebody else may come in his place.</summary>
    internal sealed class PartySwap
    {
        // How full the gauges of the party can still be when one of them leaves and nobody comes.
        private const float MOST_GAUGE = 0.95f;

        private readonly CourseFacts facts;

        public PartySwap(CourseFacts facts) => this.facts = facts;

        /// <summary>See <see cref="ICourse.Swap"/>. Asked only while it is fought.</summary>
        public void Swap(string who, string with)
        {
            Fighter leaving = facts.Party.FirstOrDefault(one => CourseNames.IsSame(one.Member.Name, who));
            if (leaving == null || facts.Party.Count() == 1)
            {
                return;
            }

            // Before the other one's spot is free, which is not for who comes.
            Spot spot = SpotFor(with);
            Fighter coming = ChangeParty(leaving, spot == null ? null : with);
            StopChoosing();
            if (coming != null && facts.Pieces.Stage.Bring(coming))
            {
                facts.Join(coming, spot);
            }
            else
            {
                coming = null;
                HoldBackParty();
            }

            TakeOut(leaving);
            facts.Pieces.Screen.Begin(facts.Battle, facts.Course, facts.Story.Party);
            if (coming != null)
            {
                SendIn(coming);
            }
        }

        // Null when he cannot come.
        private Spot SpotFor(string name)
        {
            bool canCome = name != null && CourseNames.CharacterOf(facts.Battle.Level, name) != null
                && !facts.Story.Party.Has(name);
            return canCome ? FreeSpot(BlockWords.KEPT_FOR, name) ?? FreeSpot(BlockWords.ALSO_KEPT_FOR, name) : null;
        }

        private Spot FreeSpot(string key, string name) => facts.Battle.Spots.FirstOrDefault(one =>
            facts.Battle.At(one) == null && one.Block.Word(key).Contains(name, StringComparison.Ordinal));

        /// <param name="with">Null for nobody.</param>
        /// <returns>Who comes; null when he cannot join, and when the data does not have him.</returns>
        private Fighter ChangeParty(Fighter leaving, string with)
        {
            Party party = facts.Story.Party;
            facts.Neighbours.Members.Leave(party, leaving.Member.Name);
            return with != null && facts.Neighbours.Members.Join(party, with)
                ? facts.Pieces.Fighters.Of(party.Find(with), CourseNames.NumberOfCharacter(facts.Battle, with))
                : null;
        }

        private void StopChoosing()
        {
            facts.Battle.Stops = 1;
            facts.Battle.Choosing = null;
            facts.Battle.News.Clear();
            facts.Battle.Barred.Clear();
        }

        private void HoldBackParty()
        {
            foreach (Fighter one in facts.Party)
            {
                one.Gauge = Math.Min(one.Gauge, MOST_GAUGE);
            }
        }

        private void TakeOut(Fighter leaving)
        {
            facts.Pieces.Turns.Drop(leaving);
            facts.Pieces.Spells.Hide(leaving);
            facts.Pieces.Stage.Remove(leaving);
            facts.Pieces.Fighters.Release(leaving);
            facts.Drop(leaving);
            if (facts.Battle.Turn?.Who == leaving)
            {
                facts.Battle.Turn = null;
            }
        }

        private void SendIn(Fighter coming)
        {
            // The view goes with him, so it gets a spot that is where he is.
            facts.Pieces.View.LetGo();
            facts.Pieces.View.LookAt(new Spot(coming.Spot.Block, coming.Body));
            facts.Pieces.Stage.Arm(coming);
            facts.Pieces.Stage.Arrive(coming, () => BeThere(coming));
        }

        private void BeThere(Fighter coming)
        {
            if (facts.HasEnded || !facts.Battle.Fighters.Contains(coming)
                || !facts.Tell(coming.Spot.Block, BlockWords.PARTY_ARRIVES))
            {
                return;
            }

            facts.Pieces.Spells.Reveal(coming);
            facts.Pieces.Stage.GoBack(coming);
            facts.Pieces.Turns.EndTurn();
        }
    }
}
