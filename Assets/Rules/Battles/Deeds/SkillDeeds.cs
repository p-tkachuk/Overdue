using System;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Has somebody pay for a battle skill, and hands it on by its kind.</summary>
    internal sealed class SkillDeeds
    {
        // Keys of the record of a skill, and the kinds of it.
        private const string COST = "bouge_cost", KIND = "attack_type";
        private const string AT_ONE = "point", AT_ONE_WHO_IS_STUNNED = "setup", AT_ALL = "all", GIFT = "unique";

        // The one who does not strike by such a skill as others do, but looks.
        private const string LOOKS = "Rho";

        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly BlowPlans plans;
        private readonly BlowDeeds blows;
        private readonly GiftDeeds gifts;
        private readonly LookDeeds looks;

        public SkillDeeds(
            Battle battle, RunningDeeds deeds, BlowPlans plans, BlowDeeds blows, GiftDeeds gifts, LookDeeds looks)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.plans = plans;
            this.blows = blows;
            this.gifts = gifts;
            this.looks = looks;
        }

        public void Use(RunningDeed deed, Turn turn)
        {
            Fighter who = turn.Who;
            GameRecord skill = turn.Record;
            who.Member.Bouge = Math.Max(0f, who.Member.Bouge - skill.Number(COST));
            battle.TellBars();

            bool stuns = skill.Is(KIND, AT_ONE_WHO_IS_STUNNED);
            if (stuns && string.Equals(who.Record.Name, LOOKS, StringComparison.OrdinalIgnoreCase))
            {
                looks.Begin(deed, turn);
            }
            else if (skill.Is(KIND, GIFT))
            {
                gifts.Give(deed, turn);
            }
            else if (stuns || skill.Is(KIND, AT_ONE) || skill.Is(KIND, AT_ALL))
            {
                BlowPlan plan = plans.Skill(turn);
                plan.IsShownByRing = skill.Is(KIND, AT_ALL);
                plan.Stunned = stuns ? turn.At : null;
                blows.Strike(deed, plan);
            }
            else
            {
                // The data has no other kind.
                deeds.End(deed);
            }
        }
    }
}
