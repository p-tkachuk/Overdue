using System.Collections.Generic;
using System.Linq;
using Overdue.Dialogs;

namespace Overdue.Battles
{
    /// <summary>
    /// Brings somebody from spot to spot. When he sets out, it is the course that is told of his arrival, and not who
    /// has asked for the step.
    /// </summary>
    internal sealed class StepDeeds
    {
        // The key of a spot's entry for one of the party who leaves it.
        private const string LEFT = "event_partyleave";

        // The variables by which the entry of a way knows who goes and where to.
        private const string WHO = "g_MonsterIndex", WHERE = "g_TargetIndex";

        private readonly Battle battle;
        private readonly ICourse course;
        private readonly IDialogsRun dialogs;
        private readonly RunningDeeds deeds;
        private readonly IField field;
        private readonly IStage stage;
        private readonly IBattleView view;

        public StepDeeds(
            Battle battle, ICourse course, IDialogsRun dialogs, RunningDeeds deeds, IField field, IStage stage,
            IBattleView view)
        {
            this.battle = battle;
            this.course = course;
            this.dialogs = dialogs;
            this.deeds = deeds;
            this.field = field;
            this.stage = stage;
            this.view = view;
        }

        /// <summary>One step on the way to a spot, however far it is. Without a way there the deed is over.</summary>
        /// <param name="aim">Null for nowhere.</param>
        public void StepTowards(RunningDeed deed, Fighter who, Spot aim)
        {
            IReadOnlyList<Spot> path = aim == null ? null : field.PathTo(battle, who.Spot, aim);
            if (path == null || path.Count == 0)
            {
                deeds.End(deed);
            }
            else
            {
                Step(deed, who, path[0]);
            }
        }

        /// <summary>A step to a spot beside his. When he cannot go there, the deed is over.</summary>
        public void Step(RunningDeed deed, Fighter who, Spot to)
        {
            Spot from = who.Spot;
            if (!from.LeadsTo(to) || battle.At(to) != null)
            {
                deeds.End(deed);
                return;
            }

            deed.Then = course.EndStep;
            if (DeedClass.IsCharacter(who))
            {
                course.Tell(from.Block, LEFT);
                if (deed.IsUntold || !deeds.GoesOn(deed))
                {
                    // That has decided the battle.
                    return;
                }
            }

            who.Spot = to;
            string entry = from.Ways.FirstOrDefault(way => way.To == to.Block.Number).Entry;
            if (entry == null)
            {
                view.LookAt(to);
                stage.Step(who, () => deeds.End(deed));
            }
            else
            {
                GoByEntry(deed, who, to, entry);
            }
        }

        private void GoByEntry(RunningDeed deed, Fighter who, Spot to, string entry)
        {
            dialogs.Set(WHO, who.Body.Number);
            dialogs.Set(WHERE, to.Entity.Number);
            if (dialogs.Run(entry))
            {
                // It tells the course itself when he is there.
                deeds.HandOver(deed);
            }
            else
            {
                deeds.End(deed);
            }
        }
    }
}
