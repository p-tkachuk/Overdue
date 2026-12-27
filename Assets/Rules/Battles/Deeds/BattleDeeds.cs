using System;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Scenes;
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
        private readonly Dice dice;
        private readonly Action<string> log;

        // Of the battle that goes on. Null before the first one.
        private RunningDeeds deeds;
        private BlowDeeds blowDeeds;
        private StepDeeds stepDeeds;
        private MoveDeeds moveDeeds;
        private EntranceDeeds entranceDeeds;

        /// <param name="log">Gets a line for each record that tactics name and the data does not have.</param>
        public BattleDeeds(
            IScenes scenes, IStage stage, IField field, IBlows blows, IFighterEffects effects, ITactician tactician,
            IBattleView view, IThings things, IGameRecords records, IGameTexts texts, Dice dice, Action<string> log)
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
            this.dice = dice;
            this.log = log;
        }

        public void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs)
        {
            deeds?.Forget();
            deeds = new RunningDeeds(battle, scenes);
            var numbers = new DeedNumbers(battle, texts, deeds);
            var scripts = new DeedScripts(scenes, deeds);
            blowDeeds = new BlowDeeds(
                battle, course, deeds, new BlowWork(story, battle, field, blows, effects, things), numbers,
                new BlowScript(things, records), scripts, new DeedEnd(battle, deeds, numbers), view, texts);
            stepDeeds = new StepDeeds(battle, course, dialogs, deeds, field, stage, view);
            moveDeeds = new MoveDeeds(
                battle, course, dialogs, deeds, blowDeeds, stepDeeds,
                new EffectDeeds(battle, things, effects, numbers), field, tactician, records, dice, log);
            entranceDeeds = new EntranceDeeds(deeds, scripts);
            scenes.Fight = new DeedsForScripts(battle, deeds, numbers);
        }

        public void Do(Turn turn, Action then)
        {
            RunningDeed deed = deeds.Begin(then);
            switch (turn.Deed)
            {
                case Deed.Attack:
                    Spot spot = turn.At.Spot;
                    blowDeeds.Strike(deed, new BlowPlan(turn.Who, spot, field.CanStrike(turn.Who.Spot, spot), null));
                    break;
                case Deed.Move:
                    stepDeeds.Step(deed, turn.Who, turn.To);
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
            // Only skills spread.
        }

        public bool EndLook() => false;

        public void Stop() => deeds?.Stop();

        public void End() => scenes.Fight = null;
    }
}
