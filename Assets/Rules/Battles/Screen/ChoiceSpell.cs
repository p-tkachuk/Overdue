namespace Overdue.Battles
{
    /// <summary>He casts a spell of the MysTech device that he wears.</summary>
    internal sealed class ChoiceSpell : ChoicePlanOfList
    {
        private readonly string device;
        private readonly ChoiceSight sight;
        private readonly ChoiceDevices devices;
        private readonly int power;

        /// <param name="device">The name of his device, as the player sees it.</param>
        /// <param name="power">The place of the power in its row, from 0. There need not be one.</param>
        public ChoiceSpell(string device, ChoiceSight sight, ChoiceDevices devices, int power)
        {
            this.device = device;
            this.sight = sight;
            this.devices = devices;
            this.power = power;
        }

        public override ChoiceKind Kind => ChoiceKind.Device;

        public override bool IsThere => true;

        public override ChoiceVerdict Judge(Fighter user, Fighter target) =>
            (target.Side == Side.Party && target.IsDead) || !CanBeFirst(user, target)
                ? new ChoiceVerdict(Aimed.Refused, "NoLineOfSightTo", user.Member.Name, target.Member.Name)
                : JudgeFirst(user, target);

        public override bool IsKindTo(Fighter target) => target.Side == Side.Party;

        public override bool ForgetsRefused(Fighter target) => false;

        public override bool CanBeFirst(Fighter user, Fighter target) =>
            target == user || (!ChoiceSight.IsHidden(target) && sight.IsClear(user, target));

        public override ChoiceVerdict JudgeFirst(Fighter user, Fighter target) => new ChoiceVerdict(
            Aimed.Open, target.Side == Side.Party ? "UseMystechDeviceOnFriend" : "UseMystechDeviceOnEnemy",
            user.Member.Name, device, target.Member.Name);

        public override Turn TurnAt(Fighter user, Fighter target) => devices.Cast(user, target, power);
    }
}
