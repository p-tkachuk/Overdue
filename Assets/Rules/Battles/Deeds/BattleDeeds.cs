using System;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Sounds;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// What fighters do in their turns, how they come into a battle and how they fall. This puts the pieces together
    /// anew for each battle and hands each deed to the one that carries it out.
    /// </summary>
    public sealed class BattleDeeds : IDeeds
    {
        private readonly IScenes scenes;
        private readonly IStage stage;
        private readonly IField field;
        private readonly IBlows blows;
        private readonly IFighterEffects effects;
        private readonly ITactician tactician;
        private readonly IBattleView view;
        private readonly IThings things;
        private readonly IGameRecords records;
        private readonly IGameTexts texts;
        private readonly ISounds sounds;
        private readonly Dice dice;
        private readonly BlowScripts blowScripts;
        private readonly Choices choices;
        private readonly Action<string> log;

        // Of the battle that goes on. Null before the first one.
        private RunningDeeds deeds;
        private BlowRing ring;
        private BlowPlans plans;
        private BlowDeeds blowDeeds;
        private StepDeeds stepDeeds;
        private MoveDeeds moveDeeds;
        private ItemDeeds itemDeeds;
        private SkillDeeds skillDeeds;
        private LookDeeds lookDeeds;
        private SpotDeeds spotDeeds;
        private EntranceDeeds entranceDeeds;

        /// <param name="files">For which scripts there are.</param>
        /// <param name="choices">What the player has chosen in the start menu.</param>
        /// <param name="log">Gets a line for each record that tactics name and the data does not have.</param>
        public BattleDeeds(
            IScenes scenes, IStage stage, IField field, IBlows blows, IFighterEffects effects, ITactician tactician,
            IBattleView view, IThings things, IGameRecords records, IGameTexts texts, ISounds sounds, Dice dice,
            IGameFiles files, Choices choices, Action<string> log)
        {
            this.scenes = scenes;
            this.stage = stage;
            this.field = field;
            this.blows = blows;
            this.effects = effects;
            this.tactician = tactician;
            this.view = view;
            this.things = things;
            this.records = records;
            this.texts = texts;
            this.sounds = sounds;
            this.dice = dice;
            blowScripts = new BlowScripts(files, choices);
            this.choices = choices;
            this.log = log;
        }

        public void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs)
        {
            deeds?.Forget();
            deeds = new RunningDeeds(battle, scenes);
            var numbers = new DeedNumbers(battle, texts, deeds);
            var scripts = new DeedScripts(scenes, deeds);
            var end = new DeedEnd(battle, deeds);
            var entries = new ShotEntries(course);
            var waiting = new WaitingBodies(battle.Level);
            ring = new BlowRing(deeds, numbers, sounds);
            plans = new BlowPlans(things, new DeedWeapons(things, records), blowScripts);
            blowDeeds = new BlowDeeds(
                battle, deeds, new BlowWork(story, battle, field, blows, effects), numbers, scripts,
                new BlowEnd(battle, deeds, numbers, ring, entries, scripts, end, texts), view);
            stepDeeds = new StepDeeds(battle, course, dialogs, deeds, field, stage, view);
            moveDeeds = new MoveDeeds(
                battle, course, dialogs, deeds, plans, blowDeeds, stepDeeds,
                new EffectDeeds(battle, things, effects, numbers), field, tactician, records, dice, log);
            itemDeeds = new ItemDeeds(
                story.Party, battle, things, effects, stage, view, deeds, numbers, scripts, entries, end);
            lookDeeds = new LookDeeds(battle, deeds, things, effects, scripts, end, texts);
            skillDeeds = new SkillDeeds(
                battle, deeds, plans, blowDeeds,
                new GiftDeeds(battle, deeds, things, effects, scripts, end, texts), lookDeeds);
            spotDeeds = new SpotDeeds(course, dialogs, deeds);
            entranceDeeds = new EntranceDeeds(deeds, scripts, waiting, choices);
            scenes.Fight = new DeedsForScripts(battle, numbers, ring, waiting);
        }

        public void Do(Turn turn, Action then)
        {
            RunningDeed deed = deeds.Begin(then);
            switch (turn.Deed)
            {
                case Deed.Attack:
                    Spot spot = turn.At.Spot;
                    blowDeeds.Strike(deed, plans.Plain(turn.Who, spot, field.CanStrike(turn.Who.Spot, spot)));
                    break;
                case Deed.Move:
                    stepDeeds.Step(deed, turn.Who, turn.To);
                    break;
                case Deed.Item:
                    itemDeeds.Use(deed, turn.Who, turn.At, turn.Record);
                    break;
                case Deed.Skill:
                    skillDeeds.Use(deed, turn);
                    break;
                case Deed.Use:
                    spotDeeds.Use(deed, turn.Who, turn.To);
                    break;
                default:
                    deeds.End(deed);
                    break;
            }
        }

        public void Do(Fighter who, Move move, Action then) => moveDeeds.Do(deeds.Begin(then), who, move);

        public void Fall(Fighter who, Action then) => entranceDeeds.Fall(deeds.Begin(then), who);

        public void Bring(Fighter who, string script, Action then) =>
            entranceDeeds.Bring(deeds.Begin(then), who, script);

        public void Tick()
        {
            ring?.Tick();
            lookDeeds?.Tick();
        }

        public void Stop()
        {
            lookDeeds?.Stop();
            deeds?.Stop();
        }

        public void End() => scenes.Fight = null;
    }
}
