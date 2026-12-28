using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Mystech;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>Carries out spells, from the moment that somebody casts one until all of it was shown.</summary>
    internal sealed class SpellCaster
    {
        private const string MAIN = "m1fx_", SMALL = "m2fx_", SECOND = "01_secondary";
        private const string FRIENDLY = "+", HOSTILE = "-";
        private const string GRADE_DIGITS = "00";
        private const string MISSED_TEXT = "Missed", DAMAGE_TEXT = "TakesDamage";

        private readonly Battle battle;
        private readonly WornSpells worn;
        private readonly SpellWork work;
        private readonly SpellNumbers numbers;
        private readonly SpellCasts casts;
        private readonly SpellScripts scripts;
        private readonly SpellReports reports;
        private readonly ISceneFight others;
        private readonly IBugs bugs;
        private readonly IGameTexts texts;

        /// <param name="others">Who lets the numbers rise.</param>
        public SpellCaster(
            Battle battle, WornSpells worn, SpellWork work, SpellNumbers numbers, SpellCasts casts,
            SpellScripts scripts, SpellReports reports, ISceneFight others, IBugs bugs, IGameTexts texts)
        {
            this.battle = battle;
            this.worn = worn;
            this.work = work;
            this.numbers = numbers;
            this.casts = casts;
            this.scripts = scripts;
            this.reports = reports;
            this.others = others;
            this.bugs = bugs;
            this.texts = texts;
        }

        /// <param name="then">Is run when all was shown, or at once when nothing comes of it.</param>
        public void Cast(Turn turn, Action then)
        {
            Spell spell = worn.Find(turn);
            if (spell == null)
            {
                reports.Finish(then);
                return;
            }

            IReadOnlyList<SpellHit> hits = work.Cast(spell, turn.Who, turn.At);
            casts.StopScenes();
            if (hits[0].HasMissed)
            {
                reports.Finish(then);
                return;
            }

            // How it looks goes by the last one to whom it has done anything.
            string sign = hits.Last(one => !one.HasMissed).IsFriendly ? FRIENDLY : HOSTILE;
            var cast = new SpellCast(
                turn.Who, hits, numbers.Of(hits), MAIN + bugs.Kinds[spell.Kind].Code + sign, then);
            casts.Begin(cast);
            Show(cast, spell);
        }

        private void Show(SpellCast cast, Spell spell)
        {
            Entity from = cast.By.Body, to = cast.Aimed.Who.Body;
            string grade = spell.Grade.ToString(GRADE_DIGITS, CultureInfo.InvariantCulture);
            string main = scripts.Nearest(SpellScripts.FOLDER + cast.Scripts + grade);
            if (main != null)
            {
                // It can be over, and the next one can have begun, when this returns.
                cast.Main = scripts.PlayWithView(main, from, to, () => EndMain(cast));
            }

            foreach (int kind in spell.KindsOnNodes)
            {
                string small = scripts.Nearest(SpellScripts.FOLDER + SMALL + bugs.Kinds[kind].Code);
                if (small != null)
                {
                    scripts.PlayBeside(small, from, to);
                }
            }

            if (main == null)
            {
                EndMain(cast);
            }
        }

        private void EndMain(SpellCast cast)
        {
            if (!casts.GoesOn(cast))
            {
                return;
            }

            cast.IsMainOver = true;
            cast.IsRingOn = false;
            if (!cast.HasShownNumbers)
            {
                cast.HasShownNumbers = true;
                others.ShowDamage();
            }

            string second = SpellScripts.FolderOf(cast.Aimed.Who) + cast.Scripts + SECOND;
            foreach (SpellHit hit in cast.Hits)
            {
                scripts.PlayBeside(second, hit.Who.Body, hit.Who.Body, () => EndSecond(cast, hit.Who));
            }
        }

        // The word is about the one at whom it was aimed each time, whoever the script was played on.
        private void EndSecond(SpellCast cast, Fighter on)
        {
            if (!casts.GoesOn(cast))
            {
                return;
            }

            SpellHit aimed = cast.Aimed;
            if (aimed.Harm == 0)
            {
                battle.News.Enqueue(texts.Text(MISSED_TEXT));
            }
            else
            {
                battle.News.Enqueue(texts.Text(DAMAGE_TEXT, aimed.Who.Record.Name, aimed.Harm));
                reports.TellHit(on.Spot);
            }

            cast.Awaited--;
            if (cast.Awaited == 0)
            {
                casts.End(cast);
                reports.Finish(cast.Then);
            }
        }
    }
}
