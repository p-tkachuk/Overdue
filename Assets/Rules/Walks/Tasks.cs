using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Who can walk by ticks at all, and whether he has a reason to.</summary>
    internal static class Tasks
    {
        public static bool CanWalk(Entity who) => who.Kind != null
            && (who.Kind.Nature == Nature.Character || who.Kind.Nature == Nature.Member
                || who.Kind.Nature == Nature.Flyer);

        /// <summary>What he does in a tick: the first of all that he has to do.</summary>
        /// <param name="now">This tick of the level.</param>
        /// <param name="isHeldUp">Whether nobody in the level goes on by himself now.</param>
        public static Duty FirstOf(WalkState walk, long now, bool isHeldUp) =>
            walk.DoorUntil > now ? Duty.Door
            : walk.StandsUntil > 0 ? Duty.Wait
            : walk.Errand != null ? Duty.Errand
            : isHeldUp || walk.IsKept ? Duty.None
            : walk.Follows != null ? Duty.Follow
            : walk.Corner != null ? Duty.Path
            : Duty.None;

        /// <summary>Whether there is anything left that ticks have to do for him.</summary>
        public static bool HasSome(WalkState walk) =>
            walk.Corner != null || walk.StandsUntil > 0 || walk.Errand != null || walk.Follows != null;
    }
}
