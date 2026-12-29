using System;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// The spells of battles, and what is seen of the effects that are on somebody. It puts together what does that,
    /// anew for each battle.
    /// </summary>
    public sealed class BattleSpells : IBattleSpells
    {
        private readonly IScenes scenes;
        private readonly IField field;
        private readonly IBlows blows;
        private readonly IFighterEffects effects;
        private readonly ISpells spells;
        private readonly IBugs bugs;
        private readonly IBattleView view;
        private readonly IGameTexts texts;
        private readonly SpellScripts scripts;
        private readonly WornSpells worn;

        // Those of the battle that goes on; null before the first one.
        private SpellReports reports;
        private SpellCasts casts;
        private SpellCaster caster;
        private EffectLoops loops;
        private EffectShows shows;

        public BattleSpells(
            IScenes scenes, IField field, IBlows blows, IFighterEffects effects, ISpells spells, IDevices devices,
            IBugs bugs, IThings things, IGameRecords records, IBattleView view, IGameTexts texts, IGameFiles files,
            Choices choices)
        {
            this.scenes = scenes;
            this.field = field;
            this.blows = blows;
            this.effects = effects;
            this.spells = spells;
            this.bugs = bugs;
            this.view = view;
            this.texts = texts;
            scripts = new SpellScripts(scenes, files, choices);
            worn = new WornSpells(spells, devices, things, records);
        }

        public void Begin(Story story, Battle battle, ICourse course)
        {
            reports?.Forget();
            casts?.Forget();

            ISceneFight others = scenes.Fight;
            reports = new SpellReports(course);
            casts = new SpellCasts(battle, scenes);
            loops = new EffectLoops(battle, scripts);
            shows = new EffectShows(battle, scripts, reports, view, texts);
            caster = new SpellCaster(
                battle, worn, new SpellWork(story, battle, field, blows, effects, spells, loops),
                new SpellNumbers(battle, texts), casts, scripts, reports, others, bugs, texts);
            scenes.Fight = new SpellFight(others, battle, casts);
        }

        public void Cast(Turn turn, Action then) => caster.Cast(turn, then);

        public void Show(EffectTick tick, Action then) => shows.Show(tick, then);

        public void Reveal(Fighter who) => loops.Reveal(who);

        public void Hide(Fighter who) => loops.Hide(who);

        public void Tick()
        {
            casts.NoteStopped();
            loops.Tick();
        }

        public void Stop()
        {
            reports.Stop();
            casts.StopScenes();
            loops.Stop();
        }
    }
}
