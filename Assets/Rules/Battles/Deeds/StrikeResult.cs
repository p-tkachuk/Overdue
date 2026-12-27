namespace Overdue.Battles
{
    /// <summary>How one strike at somebody went.</summary>
    internal readonly struct StrikeResult
    {
        private readonly BlowResult result;

        public StrikeResult(Fighter at, BlowResult result)
        {
            At = at;
            this.result = result;
        }

        public Fighter At { get; }

        public bool HasLanded => result.HasLanded;

        public int Damage => result.Damage;
    }
}
