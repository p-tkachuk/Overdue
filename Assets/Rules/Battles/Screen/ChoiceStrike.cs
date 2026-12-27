using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>He strikes somebody with his weapon, or shoots at him.</summary>
    internal sealed class ChoiceStrike : ChoicePlan
    {
        private readonly GameRecord weapon;
        private readonly ChoiceSight sight;

        /// <param name="weapon">
        /// The one that he had as the command was given. Null for none: then the first aim goes by where he could
        /// strike, and no other can be made.
        /// </param>
        public ChoiceStrike(GameRecord weapon, ChoiceSight sight)
        {
            this.weapon = weapon;
            this.sight = sight;
        }

        public override ChoiceKind Kind => ChoiceKind.Weapon;

        public override bool IsThere => weapon != null;

        public override ChoiceVerdict Judge(Fighter user, Fighter target)
        {
            string he = user.Member.Name, him = target.Member.Name;
            if (target.Side == Side.Party)
            {
                return new ChoiceVerdict(Aimed.Refused, "CantAttackWith", he, him, weapon?.Name);
            }

            Aimed aimed = ReachOf(user, target);
            return aimed == Aimed.Open
                ? new ChoiceVerdict(aimed, "AttackWith", he, him, weapon?.Name)
                : new ChoiceVerdict(aimed, "IsOutOfRange", he, him);
        }

        public override bool IsKindTo(Fighter target) => false;

        public override bool ForgetsRefused(Fighter target) => target.Side == Side.Party;

        public override Turn TurnAt(Fighter user, Fighter target) => Turn.Strike(user, target);

        private Aimed ReachOf(Fighter user, Fighter target)
        {
            if (ChoiceSight.IsHidden(target))
            {
                return Aimed.Refused;
            }

            return weapon?.Has("range_damage") == true
                ? sight.IsClear(user, target) ? Aimed.Open : Aimed.NotClear
                : sight.CanStrike(user, target) ? Aimed.Open : Aimed.TooFar;
        }
    }
}
