using System;
using System.Linq;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Carries out the moves of tactics, by which somebody acts whom the player does not command.</summary>
    internal sealed class MoveDeeds
    {
        // Marks and numbers of records.
        private const string NO_MOVE = "nomove", IGNORES_SIGHT = "ignore_los";

        // One of so many chances is that somebody who wanders stays.
        private const int WANDER_CHANCES = 16;

        private readonly Battle battle;
        private readonly ICourse course;
        private readonly IDialogsRun dialogs;
        private readonly RunningDeeds deeds;
        private readonly BlowPlans plans;
        private readonly BlowDeeds blows;
        private readonly StepDeeds steps;
        private readonly EffectDeeds effects;
        private readonly IField field;
        private readonly ITactician tactician;
        private readonly IGameRecords records;
        private readonly Dice dice;
        private readonly Action<string> log;

        public MoveDeeds(
            Battle battle, ICourse course, IDialogsRun dialogs, RunningDeeds deeds, BlowPlans plans, BlowDeeds blows,
            StepDeeds steps, EffectDeeds effects, IField field, ITactician tactician, IGameRecords records, Dice dice,
            Action<string> log)
        {
            this.battle = battle;
            this.course = course;
            this.dialogs = dialogs;
            this.deeds = deeds;
            this.plans = plans;
            this.blows = blows;
            this.steps = steps;
            this.effects = effects;
            this.field = field;
            this.tactician = tactician;
            this.records = records;
            this.dice = dice;
            this.log = log;
        }

        public void Do(RunningDeed deed, Fighter who, Move move)
        {
            switch (move.Kind)
            {
                case MoveKind.Beat:
                case MoveKind.Shoot:
                case MoveKind.Attack:
                case MoveKind.Approach:
                case MoveKind.Affect:
                    DoAt(deed, who, move, tactician.Find(battle, who, move.Aim));
                    break;
                case MoveKind.Wander:
                    Wander(deed, who);
                    break;
                case MoveKind.Hide:
                    steps.StepTowards(deed, who, tactician.FindCover(battle, who));
                    break;
                case MoveKind.Bring:
                    Bring(deed, who, move);
                    break;
                default:
                    DoAtOnce(who, move);
                    deeds.End(deed);
                    break;
            }
        }

        private static string Word(Move move, int index) =>
            index < move.Words.Count ? move.Words[index] : string.Empty;

        private void DoAt(RunningDeed deed, Fighter who, Move move, Spot aim)
        {
            if (aim == null)
            {
                deeds.End(deed);
            }
            else if (move.Kind == MoveKind.Affect)
            {
                effects.PutOn(battle.At(aim), Word(move, 0));
                deeds.End(deed);
            }
            else if (move.Kind == MoveKind.Approach && aim == who.Spot)
            {
                deeds.End(deed);
            }
            else if (CanBeat(who, move, aim))
            {
                blows.Strike(deed, PlanOf(who, move, aim, true));
            }
            else if (CanShoot(who, move, aim))
            {
                blows.Strike(deed, PlanOf(who, move, aim, false));
            }
            else
            {
                steps.StepTowards(deed, who, aim);
            }
        }

        private static bool CanBeat(Fighter who, Move move, Spot aim) => move.Kind switch
        {
            MoveKind.Beat => aim == who.Spot || who.Spot.LeadsTo(aim),
            MoveKind.Attack => who.Spot.LeadsTo(aim),
            _ => false,
        };

        private bool CanShoot(Fighter who, Move move, Spot aim)
        {
            if (move.Kind != MoveKind.Shoot && move.Kind != MoveKind.Attack)
            {
                return false;
            }

            return field.CanShoot(battle, who.Spot, aim) || who.Record.Has(NO_MOVE)
                || (move.Kind == MoveKind.Shoot && records.Find(Word(move, 0))?.Number(IGNORES_SIGHT) == 1f);
        }

        private BlowPlan PlanOf(Fighter who, Move move, Spot aim, bool isBeat)
        {
            GameRecord record = RecordOf(who, move);
            return record == null ? plans.Plain(who, aim, isBeat) : plans.Special(who, aim, isBeat, record);
        }

        // Null for his plain blow.
        private GameRecord RecordOf(Fighter who, Move move)
        {
            if (move.Words.Count == 0)
            {
                return null;
            }

            GameRecord record = records.Find(move.Words[0]);
            if (record == null)
            {
                log($"There is no {move.Words[0]}, so {who.Member.Name} strikes plainly.");
            }

            return record;
        }

        private void Wander(RunningDeed deed, Fighter who)
        {
            int thrown = dice.Below(WANDER_CHANCES);
            Spot[] free = who.Spot.Ways.Select(way => battle.SpotOf(way.To))
                .Where(spot => spot != null && battle.At(spot) == null).ToArray();
            if (thrown == 0 || free.Length == 0)
            {
                deeds.End(deed);
            }
            else
            {
                steps.Step(deed, who, free[(thrown - 1) % free.Length]);
            }
        }

        private void Bring(RunningDeed deed, Fighter who, Move move)
        {
            string name = Word(move, 0);
            GameRecord record = records.Find(name);
            if (record == null)
            {
                log($"There is no {name} for {who.Member.Name} to bring.");
                deeds.End(deed);
            }
            else
            {
                string script = DeedClass.Script(who, Word(move, 2));
                course.Bring(record, Word(move, 1), script, () => deeds.End(deed));
            }
        }

        private void DoAtOnce(Fighter who, Move move)
        {
            string first = Word(move, 0), second = Word(move, 1);
            switch (move.Kind)
            {
                case MoveKind.Invoke:
                    dialogs.Run(first);
                    break;
                case MoveKind.SetNumber:
                    dialogs.Set(first, dialogs.Number(second));
                    break;
                case MoveKind.SetText:
                    dialogs.Set(first, dialogs.Text(second));
                    break;
                case MoveKind.GoAgain:
                    effects.GoAgain(who);
                    break;
            }
        }
    }
}
