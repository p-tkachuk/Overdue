using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Carries out the battle skills that strike nobody: for oneself, for the whole party, or about NRG. No scene is
    /// stopped for them, and nobody is told of them.
    /// </summary>
    internal sealed class GiftDeeds
    {
        // The text that has the name of the one skill by which NRG is given.
        private const string GIVES_NRG = "TransferNrg";

        private const string IN_VAIN_TEXT = "TransferCancelled";

        // The key of what a skill does to him who uses it, when it does something else to the other.
        private const string OWN_EFFECT = "self_effect";

        // Names of effects.
        private const string FOR_PARTY = "party", TAKES_NRG = "nrg";

        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly IThings things;
        private readonly IFighterEffects effects;
        private readonly DeedScripts scripts;
        private readonly DeedEnd end;
        private readonly IGameTexts texts;

        public GiftDeeds(
            Battle battle, RunningDeeds deeds, IThings things, IFighterEffects effects, DeedScripts scripts,
            DeedEnd end, IGameTexts texts)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.things = things;
            this.effects = effects;
            this.scripts = scripts;
            this.end = end;
            this.texts = texts;
        }

        public void Give(RunningDeed deed, Turn turn)
        {
            GameRecord skill = turn.Record;
            IReadOnlyList<Effect> all = things.Effects(skill.Text(DeedSkill.EFFECT));
            string own = skill.Text(OWN_EFFECT);
            if (string.Equals(skill.Name, texts.Text(GIVES_NRG), StringComparison.OrdinalIgnoreCase))
            {
                GiveNrg(deed, turn);
            }
            else if (own.Length > 0)
            {
                Put(turn.At, all);
                Put(turn.Who, things.Effects(own));
                Show(deed, turn, turn.At, Taken(turn.At, all));
            }
            else if (all.Any(one => one.Name == FOR_PARTY))
            {
                foreach (Fighter one in battle.Fighters.Where(one => one.Side == Side.Party).ToArray())
                {
                    Put(one, all);
                }

                Show(deed, turn, turn.Who, null);
            }
            else
            {
                Put(turn.Who, all);
                Show(deed, turn, turn.At, null);
            }
        }

        private static Rising Number(Fighter over, string sign, float amount, RisingKind kind) =>
            new Rising(over, sign + ((int)amount).ToString(CultureInfo.InvariantCulture), kind);

        // What it takes, whatever he really had.
        private static Rising Taken(Fighter from, IReadOnlyList<Effect> all)
        {
            Effect taken = all.FirstOrDefault(one => one.Name == TAKES_NRG);
            return taken.Name == null ? null : Number(from, "-", taken.Amount, RisingKind.NrgTaken);
        }

        private void Put(Fighter on, IReadOnlyList<Effect> all) => effects.Put(on, all, lasts: false);

        // All that he has, but no more than the other can hold.
        private void GiveNrg(RunningDeed deed, Turn turn)
        {
            Member giver = turn.Who.Member, taker = turn.At.Member;
            float amount = Math.Min(giver.Nrg, taker.MostNrg - taker.Nrg);
            if (amount > 0f)
            {
                giver.Nrg -= amount;
                taker.Nrg += amount;

                // A gift too small to be a number looks like a loss.
                RisingKind kind = amount < 1f ? RisingKind.NrgTaken : RisingKind.NrgGiven;
                Show(deed, turn, turn.At, Number(turn.At, string.Empty, amount, kind));
                return;
            }

            battle.Rising.Add(new Rising(turn.At, texts.Text(IN_VAIN_TEXT), RisingKind.Nothing));
            battle.TellBars();
            effects.MakeReady(turn.Who);
            deeds.End(deed);
        }

        /// <param name="number">What rises when it has been shown; null for nothing.</param>
        private void Show(RunningDeed deed, Turn turn, Fighter at, Rising number) => scripts.Play(
            deed, DeedSkill.Script(turn.Record), hasView: true, (turn.Who.Body, at.Body), () =>
            {
                if (number != null)
                {
                    battle.Rising.Add(number);
                }

                end.Close(deed);
            });
    }
}
