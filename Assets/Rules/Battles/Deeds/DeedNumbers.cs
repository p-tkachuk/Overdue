using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>The numbers and words that rise from those to whom something is done, and when they do.</summary>
    internal sealed class DeedNumbers
    {
        // The effect by which the party sees how much health others have left.
        private const string SEES_HEALTH = "see_hp";

        private const string MISS_TEXT = "Miss", LEFT_TEXT = "LeftOfHealth";
        private const double HALF = 0.5;

        private readonly Battle battle;
        private readonly IGameTexts texts;
        private readonly RunningDeeds deeds;

        public DeedNumbers(Battle battle, IGameTexts texts, RunningDeeds deeds)
        {
            this.battle = battle;
            this.texts = texts;
            this.deeds = deeds;
        }

        /// <summary>
        /// What rises after strikes waits from now on for its moment. Asked when all of them are worked out, as it can
        /// say what health is left.
        /// </summary>
        public void Await(RunningDeed deed, IEnumerable<StrikeResult> strikes)
        {
            deed.Numbers = strikes.Where(one => !one.HasLanded || one.Damage != 0)
                .Select(one => new Rising(one.At, Said(one), isGood: false)).ToArray();
            foreach (Rising number in deed.Numbers)
            {
                battle.ToRise.Add(number);
            }
        }

        /// <summary>How a number is written that rises from somebody.</summary>
        /// <param name="number">Above 0.</param>
        public string Harm(Fighter over, int number)
        {
            string written = number.ToString(CultureInfo.InvariantCulture);
            if (DeedClass.IsCharacter(over) || !battle.Fighters.Any(SeesHealth))
            {
                return written;
            }

            double left = Math.Floor(over.Member.Health + HALF);
            return written + "/" + left.ToString(CultureInfo.InvariantCulture) + texts.Text(LEFT_TEXT);
        }

        /// <summary>
        /// It is the moment to show what has been done. What waits rises, whoever has put it there. When nothing waits,
        /// what a deed that goes on has let rise does so again.
        /// </summary>
        public void Show()
        {
            battle.TellBars();
            if (battle.ToRise.Count > 0)
            {
                foreach (Rising number in battle.ToRise)
                {
                    battle.Rising.Add(number);
                }

                battle.ToRise.Clear();
            }
            else
            {
                RiseAgain(deeds.Last(one => one.HasShownNumbers));
            }

            deeds.NoteShownNumbers();
        }

        private static bool SeesHealth(Fighter one) =>
            one.Side == Side.Party && one.Effects.Any(effect => effect.Name == SEES_HEALTH);

        private string Said(StrikeResult strike) =>
            strike.HasLanded ? Harm(strike.At, strike.Damage) : texts.Text(MISS_TEXT);

        private void RiseAgain(RunningDeed deed)
        {
            if (deed == null)
            {
                return;
            }

            foreach (Rising number in deed.Numbers)
            {
                battle.Rising.Add(new Rising(number.Over, number.Text, number.IsGood));
            }
        }
    }
}
