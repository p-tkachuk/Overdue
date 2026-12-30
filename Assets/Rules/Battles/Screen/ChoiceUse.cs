using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>He uses a thing or a skill on somebody.</summary>
    internal abstract class ChoiceUse : ChoicePlanOfList
    {
        /// <param name="record">Null for one that is not there, with which nothing can be aimed.</param>
        protected ChoiceUse(ChoiceUses uses, GameRecord record)
        {
            Uses = uses;
            Record = record;
        }

        /// <summary>Whether it does good, whoever is the target.</summary>
        public bool IsKind => Record != null && Uses.IsKind(Record);

        protected ChoiceUses Uses { get; }

        protected GameRecord Record { get; }

        public override bool IsThere => Record != null;

        public override bool HasArea => Record != null && Uses.HasArea(Record);

        public override bool IsKindTo(Fighter target) => IsKind;

        public override bool ForgetsRefused(Fighter target) => true;

        public override bool CanBeFirst(Fighter user, Fighter target) =>
            Record != null && Uses.IsFor(Record, user, target);

        /// <summary>The words that name the thing or the skill between the two.</summary>
        protected ChoiceVerdict Say(Aimed aimed, string words, Fighter user, Fighter target) =>
            new ChoiceVerdict(aimed, words, user.Member.Name, Record.Name, target.Member.Name);
    }
}
