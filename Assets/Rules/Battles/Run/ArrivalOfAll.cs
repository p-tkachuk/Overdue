namespace Overdue.Battles
{
    /// <summary>Those who go to their first spots. When the last one is there, the fight begins.</summary>
    internal sealed class ArrivalOfAll
    {
        private readonly CourseFacts facts;
        private int onTheirWay;
        private bool isAwaited;

        public ArrivalOfAll(CourseFacts facts) => this.facts = facts;

        /// <summary>Sends somebody to the spot that he has. He can be there at once.</summary>
        public void Send(Fighter who)
        {
            onTheirWay++;
            facts.Pieces.Stage.Arrive(who, () => Arrive(who));
        }

        /// <summary>All have been sent off, and only those are waited for who are still on their way.</summary>
        public void Await()
        {
            isAwaited = true;
            BeginWhenAllAreThere();
        }

        private void Arrive(Fighter who)
        {
            // Who was taken out on his way has no spot any more, and only counts as one who is there.
            bool hasEntry = who.Side == Side.Party && who.Spot != null;
            if (facts.HasEnded || (hasEntry && !facts.Tell(who.Spot.Block, BlockWords.PARTY_ARRIVES)))
            {
                return;
            }

            onTheirWay--;
            BeginWhenAllAreThere();
        }

        private void BeginWhenAllAreThere()
        {
            if (!isAwaited || onTheirWay > 0)
            {
                return;
            }

            facts.LetTimeGoOn();
            if (facts.Tell(facts.Arena, BlockWords.FIGHT_BEGINS))
            {
                facts.Battle.Phase = Phase.Fighting;
            }
        }
    }
}
