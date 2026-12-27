using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>He uses a battle skill.</summary>
    internal sealed class ChoiceSkill : ChoiceUse
    {
        private readonly ChoiceSight sight;
        private readonly ChoiceSkills skills;
        private readonly int row;

        /// <param name="record">
        /// What was at the row when it was taken; null for nothing, or for one that he could not pay for.
        /// </param>
        public ChoiceSkill(ChoiceUses uses, ChoiceSight sight, ChoiceSkills skills, int row, GameRecord record)
            : base(uses, record)
        {
            this.sight = sight;
            this.skills = skills;
            this.row = row;
        }

        public override ChoiceKind Kind => ChoiceKind.Skill;

        public override bool HasArea => Record != null && Uses.HasArea(Record);

        public override bool IsHeard => false;

        public override ChoiceVerdict Judge(Fighter user, Fighter target)
        {
            if (!Uses.IsFor(Record, user, target))
            {
                return Say(Aimed.Refused, "CantDoOn", user, target);
            }

            return target.Side == Side.Enemy && !HasArea && !sight.IsClear(user, target)
                ? new ChoiceVerdict(Aimed.Refused, "NoLineOfSightToAimed", user.Member.Name, target.Member.Name)
                : Say(Aimed.Open, "ClickToDoOn", user, target);
        }

        public override ChoiceVerdict JudgeFirst(Fighter user, Fighter target) =>
            target.Side == Side.Enemy
                ? new ChoiceVerdict(
                    Aimed.Open, "ClickToDoOnNumbered", user.Member.Name, Record.Name, target.Member.Name,
                    target.Spot?.Block.Number ?? 0)
                : Say(Aimed.Open, "ClickToDoOn", user, target);

        /// <summary>With the skill that he has at the row, whether he can pay for it or not.</summary>
        public override Turn TurnAt(Fighter user, Fighter target)
        {
            GameRecord now = skills.At(user, row);
            return now == null ? null : Turn.Skill(user, target, now);
        }
    }
}
