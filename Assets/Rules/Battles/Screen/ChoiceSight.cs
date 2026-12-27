namespace Overdue.Battles
{
    /// <summary>How somebody on one spot can get at somebody on another.</summary>
    internal sealed class ChoiceSight
    {
        private readonly ChoiceState state;
        private readonly IField field;

        public ChoiceSight(ChoiceState state, IField field)
        {
            this.state = state;
            this.field = field;
        }

        /// <summary>Whether he stands where nobody can be aimed at.</summary>
        public static bool IsHidden(Fighter one) => one.Spot?.Block.Words.ContainsKey("nontarget") == true;

        /// <summary>Whether nothing stands between them.</summary>
        public bool IsClear(Fighter from, Fighter to) =>
            from.Spot != null && to.Spot != null && field.IsClear(state.Battle, from.Spot, to.Spot);

        /// <summary>Whether he is near enough for a weapon that only strikes.</summary>
        public bool CanStrike(Fighter from, Fighter to) =>
            from.Spot != null && to.Spot != null && field.CanStrike(from.Spot, to.Spot);
    }
}
