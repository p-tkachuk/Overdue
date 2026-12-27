namespace Overdue.Battles
{
    /// <summary>
    /// What the number keys mean among targets, and which was pressed last: by that the player chooses with keys. Kept
    /// from one battle to the next.
    /// </summary>
    internal sealed class ChoiceNumbers
    {
        public const int NONE = 0;

        private readonly ChoiceState state;
        private readonly ChoiceIcons icons;

        public ChoiceNumbers(ChoiceState state, ChoiceIcons icons)
        {
            this.state = state;
            this.icons = icons;
        }

        /// <summary>Whether they are the icons of the enemies; else they are the faces of the party.</summary>
        public bool IsForEnemies { get; set; } = true;

        /// <summary>From 1 to 10.</summary>
        public int Last { get; set; } = NONE;

        /// <summary>Who has the last number on the side for which they are now; null for nobody.</summary>
        public Fighter WhoHasLast =>
            Last == NONE ? null : IsForEnemies ? icons.At(Last - 1) : state.InParty(Last - 1);
    }
}
