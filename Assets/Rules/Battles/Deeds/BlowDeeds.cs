using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Battles
{
    /// <summary>Carries out blows, from the strike to the moment when the script that shows it has ended.</summary>
    internal sealed class BlowDeeds
    {
        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly BlowWork work;
        private readonly DeedNumbers numbers;
        private readonly DeedScripts scripts;
        private readonly BlowEnd end;
        private readonly IBattleView view;

        public BlowDeeds(
            Battle battle, RunningDeeds deeds, BlowWork work, DeedNumbers numbers, DeedScripts scripts, BlowEnd end,
            IBattleView view)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.work = work;
            this.numbers = numbers;
            this.scripts = scripts;
            this.end = end;
            this.view = view;
        }

        public void Strike(RunningDeed deed, BlowPlan plan)
        {
            Fighter there = battle.At(plan.Spot);
            Fighter struck = there == null || there.IsDead ? null : there;
            deeds.StopScenes();
            deeds.Occupy(deed, struck == null ? new[] { plan.By } : new[] { plan.By, struck });

            IReadOnlyList<StrikeResult> strikes = work.Strike(plan, struck);
            StrikeResult? first = struck == null ? (StrikeResult?)null : strikes[0];
            IReadOnlyList<Rising> rising = numbers.Await(deed, strikes);
            view.LookAt(plan.Spot, isHit: true);

            int around = struck == null ? 0 : 1;
            deed.RingStops = plan.IsShownByRing
                ? strikes.Zip(rising, (strike, number) => StopAt(plan.By, strike.At, number)).Skip(around).ToList()
                : new List<RingStop>();
            IReadOnlyList<Fighter> beside = strikes.Skip(around).Select(one => one.At)
                .Where(one => one != plan.By && one != struck).ToList();

            Entity target = plan.Target ?? (struck == null ? plan.Spot.Entity : struck.Body);
            bool hasMissed = first.HasValue && !first.Value.HasLanded;
            scripts.Play(
                deed, hasMissed ? plan.ScriptOfMiss : plan.Script, plan.HasView, (plan.By.Body, target),
                () => end.Close(deed, plan, first, beside));
        }

        private static RingStop StopAt(Fighter by, Fighter at, Rising number) =>
            new RingStop(at, number, Vector3.Distance(by.Body.Place, at.Body.Place));
    }
}
