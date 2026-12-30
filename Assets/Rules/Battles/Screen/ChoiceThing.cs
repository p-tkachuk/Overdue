using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>He uses a thing that the party carries.</summary>
    internal sealed class ChoiceThing : ChoiceUse
    {
        private readonly ChoiceThings things;
        private readonly int row;

        /// <param name="record">What was at the row when it was taken; null for nothing.</param>
        public ChoiceThing(ChoiceUses uses, ChoiceThings things, int row, GameRecord record)
            : base(uses, record)
        {
            this.things = things;
            this.row = row;
        }

        public override ChoiceKind Kind => ChoiceKind.Thing;

        // One for a whole side is refused to nobody whom he points at, whomever it is for, as in the game.
        public override ChoiceVerdict Judge(Fighter user, Fighter target) =>
            HasArea || Uses.IsFor(Record, user, target)
                ? JudgeFirst(user, target)
                : Say(Aimed.Refused, "CantUseOn", user, target);

        public override ChoiceVerdict JudgeFirst(Fighter user, Fighter target) =>
            Say(Aimed.Open, "ClickToUseOn", user, target);

        public override bool IsKindToFirst(Fighter target) => IsKind;

        public override bool CountsFirst(Fighter target) => target.Side == Side.Party;

        /// <summary>What is said when it can be used on nobody; null when there is no thing.</summary>
        public ChoiceVerdict? JudgeNobody(Fighter user) =>
            Record == null
                ? (ChoiceVerdict?)null
                : new ChoiceVerdict(Aimed.Nowhere, "CantUseOnAnyone", user.Member.Name, Record.Name);

        /// <summary>With the thing that has the row now, whichever it was as the row was taken.</summary>
        public override Turn TurnAt(Fighter user, Fighter target)
        {
            GameRecord now = things.At(row);
            return now == null ? null : Turn.Item(user, target, now);
        }
    }
}
