using System;
using System.Collections.Generic;
using Overdue.Battles;
using Overdue.Dialogs;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for the pieces that have to do with turns, with what is done and with what the player sees and
    /// chooses, and writes down what is asked of them.
    /// </summary>
    internal sealed class BoutCourse
        : ITurns, IDeeds, IBattleSpells, IBattleCommands, IPlayersChoice, IBattleScreen, IBattleResults
    {
        private readonly List<string> diary;
        private IDialogsRun dialogs;

        public BoutCourse(List<string> diary) => this.diary = diary;

        /// <summary>What was handed to the commands last.</summary>
        public ICourse Course { get; private set; }

        public Battle Battle { get; private set; }

        /// <summary>Ends the script by which somebody comes.</summary>
        public Action HasCome { get; private set; }

        /// <summary>Whether such a script is over as soon as it is asked for.</summary>
        public bool ComesAtOnce { get; set; }

        /// <summary>What happens in the next tick or frame of the turns.</summary>
        public Action InTurns { get; set; }

        /// <summary>How long the last frame of the turns was.</summary>
        public float Seconds { get; private set; }

        /// <summary>Closes the pages.</summary>
        public Action ClosePages { get; private set; }

        public bool IsOpen { get; set; }

        public Fighter Asked { get; set; }

        void IBattleResults.Close()
        {
            IsOpen = false;
            diary.Add("pages shut");
        }

        void ITurns.Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs)
        {
            this.dialogs = dialogs;
            diary.Add("turns begin");
        }

        void ITurns.Tick()
        {
            diary.Add("turns tick");
            InTurns?.Invoke();
        }

        void ITurns.Frame(float seconds)
        {
            diary.Add("turns go on");
            Seconds = seconds;
            InTurns?.Invoke();
        }

        public bool CanChoose(Fighter who)
        {
            diary.Add("can choose");
            return true;
        }

        public void ChooseFor(Fighter who) => diary.Add("choose for");

        public void Choose(Turn turn) => diary.Add("choose");

        public void EndStep() => diary.Add("end step");

        public void EndTurn() => diary.Add("end turn");

        public void GoOn() => diary.Add("go on");

        public void Exchange(Spot one, Spot other) => diary.Add("exchange");

        void ITurns.Remove(Fighter who) => diary.Add("take out " + who.Member.Name);

        public void Drop(Fighter who) => diary.Add("drop turns of " + who.Member.Name);

        public void Drop(Spot spot) => diary.Add("drop turns to " + spot.Block.Number);

        public void Tell(Block block, string key)
        {
            if (block != null && block.Word(key).Length > 0)
            {
                dialogs.Run(block.Word(key));
            }
        }

        void IDeeds.Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs) =>
            diary.Add("deeds begin");

        public void Bring(Fighter who, string script, Action then)
        {
            diary.Add($"{who.Member.Name} comes by {script}");
            HasCome = then;
            if (ComesAtOnce)
            {
                then();
            }
        }

        void IDeeds.Stop() => diary.Add("deeds stop");

        void IDeeds.End() => diary.Add("deeds end");

        void IBattleSpells.Begin(Story story, Battle battle, ICourse course) => diary.Add("spells begin");

        public void Reveal(Fighter who) => diary.Add("reveal " + who.Member.Name);

        public void Hide(Fighter who) => diary.Add("hide " + who.Member.Name);

        void IBattleSpells.Stop() => diary.Add("spells stop");

        public void Take(Battle battle, ICourse course)
        {
            diary.Add(battle == null ? "commands let go" : "commands take " + battle.Name);
            Course = course ?? Course;
            Battle = battle ?? Battle;
        }

        void IBattleScreen.Begin(Battle battle, ICourse course, Party party) => diary.Add("screen begins");

        public void Open(Battle battle, Party party, Action then)
        {
            diary.Add("pages open");
            ClosePages = then;
        }

        // Nobody asks for the rest.
        IReadOnlyList<Fighter> IPlayersChoice.Party => throw new NotSupportedException();

        public bool IsAiming => throw new NotSupportedException();

        public IReadOnlyList<Fighter> Icons => throw new NotSupportedException();

        public Aimed Aimed => throw new NotSupportedException();

        public int AimedIcon => throw new NotSupportedException();

        public int AimedFace => throw new NotSupportedException();

        public bool IsWholeSide => throw new NotSupportedException();

        public bool IsKind => throw new NotSupportedException();

        public string Help => throw new NotSupportedException();

        public ChoiceCost Cost => throw new NotSupportedException();

        public IReadOnlyList<float> ShownBouge => throw new NotSupportedException();

        public void Do(Turn turn, Action then) => throw new NotSupportedException();

        public void Do(Fighter who, Move move, Action then) => throw new NotSupportedException();

        public void Fall(Fighter who, Action then) => throw new NotSupportedException();

        void IDeeds.Tick() => throw new NotSupportedException();

        public void Cast(Turn turn, Action then) => throw new NotSupportedException();

        public void Show(EffectTick tick, Action then) => throw new NotSupportedException();

        void IBattleSpells.Tick() => throw new NotSupportedException();

        void IPlayersChoice.Begin(Battle battle, ICourse course, Party party) => throw new NotSupportedException();

        public bool Press(string key) => throw new NotSupportedException();

        public void Frame(bool isPointers) => throw new NotSupportedException();

        public void Paint(List<Cutout> to) => throw new NotSupportedException();
    }
}
