using Overdue.Holding;

namespace Overdue.Scenes
{
    /// <summary>What all scenes together hold of the player's things.</summary>
    internal sealed class SceneHold
    {
        private readonly Holds holds;
        private Things kept;

        public SceneHold(Holds holds)
        {
            this.holds = holds;
        }

        /// <summary>Who would have the view if there were no scenes.</summary>
        public Holder ViewBeside
        {
            get
            {
                holds.LetGo(Holder.Scene, Things.View);
                Holder beside = holds.Of(Things.View);
                holds.Take(Holder.Scene, kept & Things.View);
                return beside;
            }
        }

        /// <summary>Holds these things, and no others any more.</summary>
        public void Keep(Things things)
        {
            holds.LetGo(Holder.Scene, kept & ~things);
            holds.Take(Holder.Scene, things & ~kept);
            kept = things;
        }
    }
}
