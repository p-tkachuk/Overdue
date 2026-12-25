using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>Who can walk by ticks at all, and whether he has a reason to.</summary>
    internal static class Tasks
    {
        public static bool CanWalk(Entity who) => who.Kind != null
            && (who.Kind.Nature == Nature.Character || who.Kind.Nature == Nature.Member
                || who.Kind.Nature == Nature.Flyer);

        /// <summary>Whether there is anything left that ticks have to do for him.</summary>
        public static bool HasSome(WalkState walk) =>
            walk.Corner != null || walk.StandsUntil > 0 || walk.Errand != null || walk.Follows != null;
    }
}
