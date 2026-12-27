using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Works out what comes of a blow. All of it has happened then, though nothing is shown yet.</summary>
    internal sealed class BlowWork
    {
        private const string BEAT_EFFECTS = "beateffect", SHOT_EFFECTS = "rangeeffect";

        // The effects that a strike does not bring itself.
        private static readonly IReadOnlyList<string> STATUSES =
            new[] { "slow", "poison", "freeze", "burn", "bane", "winky", "nuts", "psyslave" };

        private readonly Story story;
        private readonly Battle battle;
        private readonly IField field;
        private readonly IBlows blows;
        private readonly IFighterEffects effects;
        private readonly IThings things;

        public BlowWork(
            Story story, Battle battle, IField field, IBlows blows, IFighterEffects effects, IThings things)
        {
            this.story = story;
            this.battle = battle;
            this.field = field;
            this.blows = blows;
            this.effects = effects;
            this.things = things;
        }

        /// <param name="struck">Who is alive on the spot that is struck; null when the blow goes into the void.</param>
        /// <returns>
        /// Each strike in its order. The first one is that at <paramref name="struck"/>, if there is somebody.
        /// </returns>
        public IReadOnlyList<StrikeResult> Strike(BlowPlan plan, Fighter struck)
        {
            var blow = new Blow(Carried(plan));
            Reach reach = field.ReachOf(blow.Effects);
            var strikes = new List<StrikeResult>();
            if (struck != null)
            {
                // Around himself he strikes everybody once, so this strike only says how it went.
                bool isMeant = reach.Kind != ReachKind.AroundSelf;
                StrikeResult first = StrikeOne(plan.By, struck, blow, isMeant);
                strikes.Add(first);
                if (first.HasLanded && isMeant)
                {
                    PutStatuses(plan.By, struck, blow);
                }

                if (!first.HasLanded)
                {
                    return strikes;
                }
            }

            if (reach.Kind != ReachKind.One)
            {
                foreach (Fighter other in field.ReachedBy(battle, reach, Middle(plan, reach.Kind)))
                {
                    strikes.Add(StrikeOne(plan.By, other, blow, true));

                    // Not on this one: whom the blow is aimed at gets them once more for each.
                    PutStatuses(plan.By, struck, blow);
                }
            }

            return strikes;
        }

        private static Spot Middle(BlowPlan plan, ReachKind kind) => kind switch
        {
            ReachKind.AroundSelf => plan.By.Spot,
            ReachKind.AroundTarget => plan.Spot,
            _ => null,
        };

        private IReadOnlyList<Effect> Carried(BlowPlan plan) => plan.Record == null
            ? Array.Empty<Effect>()
            : things.Effects(plan.Record.Text(plan.IsBeat ? BEAT_EFFECTS : SHOT_EFFECTS));

        private StrikeResult StrikeOne(Fighter by, Fighter at, Blow blow, bool hurts)
        {
            BlowResult result = blows.Strike(story, by, at, blow);
            if (result.HasLanded && hurts)
            {
                blows.Hurt(at, result.Damage);
            }

            return new StrikeResult(at, result);
        }

        // How strong each is goes by what one more blow would do.
        private void PutStatuses(Fighter by, Fighter on, Blow blow)
        {
            if (on == null)
            {
                return;
            }

            foreach (Effect effect in blow.Effects.Where(one => STATUSES.Contains(one.Name)))
            {
                float amount = blows.Damage(story, by, on, blow) * effect.Amount;
                effects.Put(on, new[] { new Effect(effect.Name, amount) }, lasts: false);
            }
        }
    }
}
