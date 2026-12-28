using System;
using Overdue.Basics;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Somebody comes into a battle that goes on, brought by a script.</summary>
    internal sealed class Newcomers
    {
        private readonly CourseFacts facts;

        public Newcomers(CourseFacts facts) => this.facts = facts;

        /// <summary>See <see cref="ICourse.Bring"/>. In any phase; before and behind the fight nobody comes.</summary>
        public Fighter Bring(GameRecord record, string spot, string script, Action then)
        {
            Battle battle = facts.Battle;
            bool canCome = battle.Phase == Phase.Arriving || battle.Phase == Phase.Fighting;
            Spot his = canCome ? SpotOf(spot) : null;
            if (his != null)
            {
                facts.Pieces.Turns.Drop(his);
            }

            if (his == null || battle.At(his) != null || record == null || string.IsNullOrEmpty(script))
            {
                then?.Invoke();
                return null;
            }

            Fighter who = facts.Pieces.Fighters.Of(
                record, facts.Story.Worth, CourseNames.FreeNumber(battle, CourseNames.FIRST_NUMBER), null);
            facts.Join(who, his);
            battle.Stops++;
            facts.Pieces.Deeds.Bring(who, script, () => BeThere(who, his, then));
            return who;
        }

        private Spot SpotOf(string text)
        {
            Spot named = CourseNames.SpotOf(facts.Battle, text, StringComparison.Ordinal);
            bool isNumber = !string.IsNullOrEmpty(text) && text[0] >= '0' && text[0] <= '9';
            return named == null && isNumber ? facts.Battle.SpotOf((int)LeadingNumber.Of(text)) : named;
        }

        // The script has ended.
        private void BeThere(Fighter who, Spot spot, Action then)
        {
            if (facts.HasEnded)
            {
                return;
            }

            if (!facts.Pieces.Stage.Bring(who))
            {
                facts.Drop(who);
            }

            facts.LetTimeGoOn();
            facts.Pieces.Turns.Drop(spot);
            facts.Battle.TellBars();
            if (then != null)
            {
                then();
            }
            else
            {
                facts.Pieces.Turns.GoOn();
            }
        }
    }
}
