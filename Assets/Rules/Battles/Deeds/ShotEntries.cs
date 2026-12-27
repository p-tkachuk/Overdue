namespace Overdue.Battles
{
    /// <summary>Lets the dialogs know at which spot something has come to somebody.</summary>
    internal sealed class ShotEntries
    {
        // The key of a spot's entry for that.
        private const string SHOT_AT = "event_shot";

        private readonly ICourse course;

        public ShotEntries(ICourse course) => this.course = course;

        /// <summary>Runs the entry of a spot, unless the battle was decided since the deed began.</summary>
        /// <param name="spot">Null for one who has lost his spot since.</param>
        public void Tell(RunningDeed deed, Spot spot)
        {
            if (spot != null && !deed.IsUntold)
            {
                course.Tell(spot.Block, SHOT_AT);
            }
        }
    }
}
