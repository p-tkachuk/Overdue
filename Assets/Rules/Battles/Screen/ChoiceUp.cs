namespace Overdue.Battles
{
    /// <summary>What of a choice is up now.</summary>
    internal sealed class ChoiceUp
    {
        private readonly ChoiceState state;
        private readonly ChoiceUses uses;

        public ChoiceUp(ChoiceState state, ChoiceUses uses)
        {
            this.state = state;
            this.uses = uses;
        }

        /// <summary>
        /// Whether the player only looks at somebody. Nothing is up meanwhile; the stage is up again behind it.
        /// </summary>
        public bool IsLooking => uses.LaysOpen(state.Battle.Turn);

        /// <summary>Null for nothing. Targets can be up without anybody who is asked.</summary>
        public ChoosingOf? Stage =>
            IsLooking || (state.Asked == null && state.Stage != ChoosingOf.Target) ? (ChoosingOf?)null : state.Stage;

        /// <summary>The list that is up; null for none.</summary>
        public ChoiceList List => Stage == ChoosingOf.Row ? state.Rows.ListOf(state.Asked) : null;
    }
}
