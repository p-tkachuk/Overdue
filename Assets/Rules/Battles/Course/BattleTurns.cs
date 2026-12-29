using System;
using System.Collections.Generic;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// The course of a battle while it goes on: what comes in a tick and in a frame, and what others ask of it.
    /// </summary>
    public sealed class BattleTurns : ITurns
    {
        // The keys of entries: nobody does anything, and somebody has come to a spot by a step.
        private const string NOTHING_GOES_ON = "event_ambient";
        private const string PARTY_ARRIVES = "event_partyarrive", OTHER_ARRIVES = "event_monsterarrive";

        private readonly IDeeds deeds;
        private readonly IBattleSpells spells;
        private readonly IFighterEffects effects;
        private readonly IStage stage;
        private readonly IBattleView view;
        private readonly CourseState state = new CourseState();
        private readonly WaitingTurns waiting;
        private readonly Decision decision;
        private readonly Casualties casualties;
        private readonly OwnTurns own;
        private readonly TurnInHand inHand;
        private readonly PlayersTurns players;

        // What effects have done in a frame.
        private readonly List<EffectTick> worked = new List<EffectTick>();

        /// <param name="choices">What the player has chosen in the start menu.</param>
        /// <param name="log">Gets what is wrong in the game's data.</param>
        public BattleTurns(
            IDeeds deeds, IBattleSpells spells, IFighterEffects effects, ITactician tactician, IStage stage,
            IFighters fighters, IBattleView view, IBattleFiles files, IGameTexts texts, Choices choices,
            Action<string> log)
        {
            this.deeds = deeds;
            this.spells = spells;
            this.effects = effects;
            this.stage = stage;
            this.view = view;
            waiting = new WaitingTurns(state, effects);
            decision = new Decision(state);
            casualties = new Casualties(state, decision, waiting, deeds, spells, stage, fighters, choices);
            own = new OwnTurns(state, waiting, tactician, files, log);
            inHand = new TurnInHand(state, casualties, waiting, own, deeds, spells, stage, view, texts);
            players = new PlayersTurns(state, waiting, spells);
        }

        public void Begin(Story story, Battle battle, ICourse course, IDialogsRun dialogs)
        {
            state.Begin(story, battle, course, dialogs);
            decision.Begin();
            casualties.Begin();
            own.Begin();
            inHand.Begin();
        }

        public void Tick()
        {
            if (state.IsOver)
            {
                return;
            }

            deeds.Tick();
            if (!state.IsOver)
            {
                TakeCourse();
            }

            if (!state.IsOver)
            {
                spells.Tick();
            }
        }

        public void Frame(float seconds)
        {
            // A lesson gives bouge while the time stands, and its bar is seen all the while.
            effects.LimitBouge(state.Battle);
            if (state.Battle.IsStill)
            {
                return;
            }

            worked.Clear();
            effects.Advance(state.Battle, seconds, worked);
            foreach (EffectTick one in worked)
            {
                spells.Show(one, state.Later(casualties.Look));
                if (state.IsOver)
                {
                    return;
                }
            }
        }

        public bool CanChoose(Fighter who) => OwnTurns.IsReady(who);

        public void ChooseFor(Fighter who)
        {
            if (state.IsOver)
            {
                return;
            }

            if (who == null)
            {
                players.GiveUp();
            }
            else
            {
                players.ChooseFor(who);
            }
        }

        public void Choose(Turn turn)
        {
            if (!state.IsOver)
            {
                players.Choose(turn);
            }
        }

        public void EndStep()
        {
            Fighter who = state.Battle.Turn?.Who;
            if (state.IsOver || who == null)
            {
                return;
            }

            if (state.TellAndGoOn(who.Spot?.Block, who.Side == Side.Party ? PARTY_ARRIVES : OTHER_ARRIVES))
            {
                inHand.End(who);
            }
        }

        public void EndTurn()
        {
            if (!state.IsOver)
            {
                inHand.End(state.Battle.Turn?.Who);
            }
        }

        public void GoOn()
        {
            if (!state.IsOver)
            {
                inHand.GoOn();
            }
        }

        public void Exchange(Spot one, Spot other)
        {
            if (state.IsOver)
            {
                return;
            }

            Fighter first = state.Battle.At(one);
            Fighter second = state.Battle.At(other);
            var moved = new List<Fighter>();
            if (first != null)
            {
                first.Spot = other;
                moved.Add(first);
            }

            if (second != null && second != first)
            {
                second.Spot = one;
                moved.Add(second);
            }

            stage.Settle(moved);
        }

        public void Remove(Fighter who)
        {
            if (!state.IsOver)
            {
                casualties.Remove(who);
            }
        }

        public void Drop(Fighter who)
        {
            if (!state.IsOver)
            {
                waiting.Drop(who);
            }
        }

        public void Drop(Spot spot)
        {
            if (!state.IsOver)
            {
                waiting.Drop(spot);
            }
        }

        public void Tell(Block block, string key) => state.Tell(block, key);

        // What comes in a tick between the deeds and the spells.
        private void TakeCourse()
        {
            casualties.LookAgain();

            // For all of this tick, whoever stops the time in it or lets it go on.
            bool goesOn = !state.Battle.IsStill;
            if (goesOn)
            {
                casualties.Look();
                if (state.IsOver)
                {
                    return;
                }
            }

            if (decision.IsMade(out Outcome outcome))
            {
                state.Course.End(outcome);
                return;
            }

            if (state.Battle.Phase == Phase.Arriving)
            {
                return;
            }

            if (goesOn)
            {
                own.Give();
                if (waiting.TryTake(out Turn next))
                {
                    inHand.Start(next);
                }
            }

            if (!state.IsOver)
            {
                inHand.Continue();
            }

            if (!state.IsOver && goesOn && inHand.IsIdle)
            {
                Rest();
            }
        }

        // Nobody does anything.
        private void Rest()
        {
            view.LetGo();
            foreach (Block block in state.Battle.Layout.Blocks)
            {
                if (!state.TellAndGoOn(block, NOTHING_GOES_ON))
                {
                    return;
                }
            }

            state.Battle.Turn = null;
        }
    }
}
