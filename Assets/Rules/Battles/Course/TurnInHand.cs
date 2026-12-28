using System;
using Overdue.Files;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>
    /// How a turn begins, how far it is, and how it ends. The end can be told more often than there are turns, by a
    /// dialog or because something ends late. Then it ends what somebody else is doing, or lets the time go on once
    /// more, and players know battles in which that happens.
    /// </summary>
    internal sealed class TurnInHand
    {
        // What the record of a skill says of its kind, and the two kinds that go by who uses the skill.
        private const string KIND = "attack_type", UNIQUE = "unique", SETUP = "setup";
        private const string WITH_UNIQUE = "PAL", WITHOUT_SETUP = "Rho";

        // With fewer left of a thing, who waits to use one too does not get it.
        private const int ENOUGH = 2;

        private readonly CourseState state;
        private readonly Casualties casualties;
        private readonly WaitingTurns waiting;
        private readonly OwnTurns own;
        private readonly IDeeds deeds;
        private readonly IBattleSpells spells;
        private readonly IStage stage;
        private readonly IBattleView view;
        private readonly IGameTexts texts;

        private Progress progress;

        public TurnInHand(
            CourseState state, Casualties casualties, WaitingTurns waiting, OwnTurns own, IDeeds deeds,
            IBattleSpells spells, IStage stage, IBattleView view, IGameTexts texts)
        {
            this.state = state;
            this.casualties = casualties;
            this.waiting = waiting;
            this.own = own;
            this.deeds = deeds;
            this.spells = spells;
            this.stage = stage;
            this.view = view;
            this.texts = texts;
        }

        private enum Progress
        {
            /// <summary>Nobody does anything.</summary>
            Idle,

            /// <summary>Something is being done.</summary>
            Busy,

            /// <summary>That is over, and nobody has looked yet what comes next.</summary>
            Between,
        }

        public bool IsIdle => progress == Progress.Idle;

        /// <summary>Another battle begins.</summary>
        public void Begin() => progress = Progress.Idle;

        /// <summary>What is being done counts as over.</summary>
        public void GoOn() => progress = Progress.Between;

        /// <summary>A turn begins, whatever has become of him since it was chosen.</summary>
        public void Start(Turn turn)
        {
            Fighter who = turn.Who;
            string deed = texts.Text($"TurnName{(int)turn.Deed}");
            state.Battle.News.Enqueue(texts.Text("TurnMessage", who.Record.Name, deed));

            state.StopTime();
            who.Gauge = 0f;
            view.LetGo();
            state.Battle.Turn = turn;

            spells.Hide(who);
            if (turn.At != null)
            {
                spells.Hide(turn.At);
            }

            progress = Progress.Busy;
            Do(turn);
        }

        /// <summary>
        /// The end is told: what is being done is over, or the whole turn when nothing is being done any more.
        /// </summary>
        /// <param name="who">For whom; null when it is nobody's turn.</param>
        public void End(Fighter who)
        {
            if (progress == Progress.Busy)
            {
                progress = Progress.Between;
                return;
            }

            casualties.Look();
            if (state.IsOver)
            {
                return;
            }

            progress = Progress.Idle;
            if (who != null && !who.IsDead && state.Battle.Fighters.Contains(who))
            {
                spells.Reveal(who);
                stage.GoBack(who);
            }

            state.LetTimeGoOn();
        }

        /// <summary>
        /// Looks what comes next when something is over: he whose turn it is does another thing, or his turn ends.
        /// </summary>
        public void Continue()
        {
            if (progress != Progress.Between)
            {
                return;
            }

            Turn turn = state.Battle.Turn;
            if (turn == null)
            {
                progress = Progress.Idle;
            }
            else if (!TryMove(turn.Who))
            {
                End(turn.Who);
            }
        }

        /// <summary>
        /// Whether the time goes on once more behind a skill than behind other deeds. Then it can go on for a moment
        /// before the turn is over.
        /// </summary>
        private static bool LetsTimeGoOn(Turn skill)
        {
            string user = skill.Who.Record.Name;
            return skill.Record.Is(KIND, UNIQUE) ? IsSame(user, WITH_UNIQUE)
                : !skill.Record.Is(KIND, SETUP) || !IsSame(user, WITHOUT_SETUP);
        }

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        private void Do(Turn turn)
        {
            Fighter who = turn.Who;
            switch (turn.Deed)
            {
                case Deed.Own:
                    own.Choose(who);
                    if (!TryMove(who))
                    {
                        progress = Progress.Between;
                    }

                    break;
                case Deed.Mystech:
                    spells.Cast(turn, state.Later(() => End(who)));
                    break;
                case Deed.Item:
                    deeds.Do(turn, state.Later(() => EndItem(turn)));
                    TakeFromOthers(turn.Record);
                    break;
                case Deed.Skill:
                    deeds.Do(turn, state.Later(() => EndSkill(turn)));
                    break;
                default:
                    deeds.Do(turn, state.Later(() => End(who)));
                    break;
            }
        }

        private bool TryMove(Fighter who)
        {
            if (!own.TryTake(who, out Move move))
            {
                return false;
            }

            progress = Progress.Busy;
            deeds.Do(who, move, state.Later(() => End(who)));
            return true;
        }

        // The last one of a thing is not enough for those who wait to use one.
        private void TakeFromOthers(GameRecord item)
        {
            if (!state.IsOver && state.Story.Party.Count(item.Name) < ENOUGH)
            {
                waiting.DropItem(item);
            }
        }

        private void EndItem(Turn turn)
        {
            if (turn.At != null && turn.At != turn.Who)
            {
                spells.Hide(turn.At);
            }

            End(turn.Who);
        }

        private void EndSkill(Turn turn)
        {
            End(turn.Who);
            if (state.IsOver)
            {
                return;
            }

            spells.Reveal(turn.Who);
            if (turn.At != null)
            {
                spells.Reveal(turn.At);
            }

            if (LetsTimeGoOn(turn))
            {
                state.LetTimeGoOn();
            }
        }
    }
}
