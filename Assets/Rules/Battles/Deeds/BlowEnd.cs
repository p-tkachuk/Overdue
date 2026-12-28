using System.Collections.Generic;
using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>What comes when the script of a blow has ended.</summary>
    internal sealed class BlowEnd
    {
        private const string MISSED_TEXT = "Missed", DAMAGE_TEXT = "TakesDamage";
        private const string STUNNED = "stun";

        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly DeedNumbers numbers;
        private readonly BlowRing ring;
        private readonly ShotEntries entries;
        private readonly DeedScripts scripts;
        private readonly DeedEnd end;
        private readonly IGameTexts texts;

        public BlowEnd(
            Battle battle, RunningDeeds deeds, DeedNumbers numbers, BlowRing ring, ShotEntries entries,
            DeedScripts scripts, DeedEnd end, IGameTexts texts)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.numbers = numbers;
            this.ring = ring;
            this.entries = entries;
            this.scripts = scripts;
            this.end = end;
            this.texts = texts;
        }

        /// <param name="first">The strike at whom the blow was aimed; null when it went into the void.</param>
        /// <param name="beside">
        /// Whom it has reached besides that one, but for who strikes, whether it has missed them or not.
        /// </param>
        public void Close(RunningDeed deed, BlowPlan plan, StrikeResult? first, IReadOnlyList<Fighter> beside)
        {
            foreach (Fighter one in beside)
            {
                battle.ReachedBeside.Add(one);
            }

            if (first.HasValue)
            {
                TellOf(deed, first.Value);
            }
            else
            {
                entries.Tell(deed, plan.Spot);
            }

            ShowNumbers(deed);
            end.Show(deed);
            if (plan.Stunned != null)
            {
                scripts.PlayApart(STUNNED, plan.Stunned.Body);
            }

            deeds.End(deed);
        }

        private void TellOf(RunningDeed deed, StrikeResult strike)
        {
            if (strike.Damage == 0)
            {
                battle.News.Enqueue(texts.Text(MISSED_TEXT));
                return;
            }

            battle.News.Enqueue(texts.Text(DAMAGE_TEXT, strike.At.Record.Name, strike.Damage));
            entries.Tell(deed, strike.At.Spot);
        }

        // They rise now if the script has not said when. A ring that is still on has shown those whom it came to.
        private void ShowNumbers(RunningDeed deed)
        {
            if (ring.PutOff(deed))
            {
                battle.ToRise.Clear();
            }
            else if (!deed.HasShownNumbers)
            {
                numbers.Show();
            }
        }
    }
}
