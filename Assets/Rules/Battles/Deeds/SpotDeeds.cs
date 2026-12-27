using Overdue.Dialogs;

namespace Overdue.Battles
{
    /// <summary>Lets somebody use what is at a spot. What comes of it is up to the entry that the spot has.</summary>
    internal sealed class SpotDeeds
    {
        // The variable by which the entry knows who uses it, and the key of that entry.
        private const string USER = "@useent", USED = "event_use";

        private readonly ICourse course;
        private readonly IDialogsRun dialogs;
        private readonly RunningDeeds deeds;

        public SpotDeeds(ICourse course, IDialogsRun dialogs, RunningDeeds deeds)
        {
            this.course = course;
            this.dialogs = dialogs;
            this.deeds = deeds;
        }

        public void Use(RunningDeed deed, Fighter who, Spot spot)
        {
            dialogs.Set(USER, who.Body.Number);
            course.Tell(spot.Block, USED);
            deeds.End(deed);
        }
    }
}
