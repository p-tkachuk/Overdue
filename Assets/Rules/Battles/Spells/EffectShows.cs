using System;
using System.Globalization;
using Overdue.Files;

namespace Overdue.Battles
{
    /// <summary>Shows that an effect has worked on somebody. The battle's time stands still for as long.</summary>
    internal sealed class EffectShows
    {
        private const string SCRIPT = "m1fx_", SCRIPT_ENDING = "-01_secondary";
        private const string DAMAGE_TEXT = "TakesDamage";

        private readonly Battle battle;
        private readonly SpellScripts scripts;
        private readonly SpellReports reports;
        private readonly IBattleView view;
        private readonly IGameTexts texts;

        public EffectShows(
            Battle battle, SpellScripts scripts, SpellReports reports, IBattleView view, IGameTexts texts)
        {
            this.battle = battle;
            this.scripts = scripts;
            this.reports = reports;
            this.view = view;
            this.texts = texts;
        }

        /// <param name="then">Is run when it was shown.</param>
        public void Show(EffectTick tick, Action then)
        {
            Fighter on = tick.On;
            battle.News.Enqueue(texts.Text(DAMAGE_TEXT, on.Record.Name, tick.Damage));
            battle.Rising.Add(
                new Rising(on, tick.Damage.ToString(CultureInfo.InvariantCulture), RisingKind.Harm));
            battle.Busy.Add(on);
            battle.Stops++;
            if (on.Spot != null)
            {
                view.LookAt(on.Spot);
            }

            string script = SpellScripts.FolderOf(on) + SCRIPT + tick.Effect + SCRIPT_ENDING;
            scripts.PlayBeside(script, on.Body, on.Body, () => End(on, then));
        }

        private void End(Fighter on, Action then)
        {
            if (reports.IsForgotten)
            {
                return;
            }

            battle.Busy.Remove(on);
            battle.TellBars();

            // Dialogs can have let the time go on meanwhile.
            battle.Stops = Math.Max(0, battle.Stops - 1);
            reports.Finish(then);
        }
    }
}
