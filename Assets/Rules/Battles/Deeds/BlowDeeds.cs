using System.Collections.Generic;
using Overdue.Files;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>Carries out blows, from the strike to the moment when the script that shows it has ended.</summary>
    internal sealed class BlowDeeds
    {
        // The key of a spot's entry for a blow that has reached it.
        private const string SHOT_AT = "event_shot";

        private const string MISSED_TEXT = "Missed", DAMAGE_TEXT = "TakesDamage";

        private readonly Battle battle;
        private readonly ICourse course;
        private readonly RunningDeeds deeds;
        private readonly BlowWork work;
        private readonly DeedNumbers numbers;
        private readonly BlowScript script;
        private readonly DeedScripts scripts;
        private readonly DeedEnd end;
        private readonly IBattleView view;
        private readonly IGameTexts texts;

        public BlowDeeds(
            Battle battle, ICourse course, RunningDeeds deeds, BlowWork work, DeedNumbers numbers, BlowScript script,
            DeedScripts scripts, DeedEnd end, IBattleView view, IGameTexts texts)
        {
            this.battle = battle;
            this.course = course;
            this.deeds = deeds;
            this.work = work;
            this.numbers = numbers;
            this.script = script;
            this.scripts = scripts;
            this.end = end;
            this.view = view;
            this.texts = texts;
        }

        public void Strike(RunningDeed deed, BlowPlan plan)
        {
            Fighter there = battle.At(plan.Spot);
            Fighter struck = there == null || there.IsDead ? null : there;
            deeds.StopScenes();
            deeds.Occupy(deed, struck == null ? new[] { plan.By } : new[] { plan.By, struck });

            IReadOnlyList<StrikeResult> strikes = work.Strike(plan, struck);
            StrikeResult? first = struck == null ? (StrikeResult?)null : strikes[0];
            numbers.Await(deed, strikes);
            view.LookAt(plan.Spot, isHit: true);

            Entity target = struck == null ? plan.Spot.Entity : struck.Body;
            bool hasMissed = first.HasValue && !first.Value.HasLanded;
            scripts.Play(
                deed, script.NameOf(plan, hasMissed), BlowScript.HasView(plan), (plan.By.Body, target),
                () => End(deed, plan.Spot, first));
        }

        private void End(RunningDeed deed, Spot spot, StrikeResult? first)
        {
            if (first.HasValue)
            {
                TellOf(deed, first.Value);
            }
            else
            {
                TellSpot(deed, spot);
            }

            end.Close(deed);
        }

        private void TellOf(RunningDeed deed, StrikeResult strike)
        {
            if (strike.Damage == 0)
            {
                battle.News.Enqueue(texts.Text(MISSED_TEXT));
                return;
            }

            battle.News.Enqueue(texts.Text(DAMAGE_TEXT, strike.At.Record.Name, strike.Damage));
            TellSpot(deed, strike.At.Spot);
        }

        /// <param name="spot">Null for one who has lost his spot since.</param>
        private void TellSpot(RunningDeed deed, Spot spot)
        {
            if (spot != null && !deed.IsUntold)
            {
                course.Tell(spot.Block, SHOT_AT);
            }
        }
    }
}
