using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>
    /// What commands write into somebody's <see cref="WalkState"/>. Who has none gets one, unless what is to be written
    /// is what having none means too.
    /// </summary>
    internal static class WalkStates
    {
        public static bool IsKept(this Entity who) => who.Walk != null && who.Walk.IsKept;

        public static void Keep(this Entity who) => StateOf(who).IsKept = true;

        /// <summary>The opposite of <see cref="Keep"/>.</summary>
        public static void LetGoOn(this Entity who)
        {
            if (who.Walk != null)
            {
                who.Walk.IsKept = false;
            }
        }

        public static void PassOthers(this Entity who) => StateOf(who).PassesOthers = true;

        /// <summary>The opposite of <see cref="PassOthers"/>.</summary>
        public static void AvoidOthers(this Entity who)
        {
            if (who.Walk != null)
            {
                who.Walk.PassesOthers = false;
            }
        }

        public static void PassFences(this Entity who) => StateOf(who).PassesFences = true;

        private static WalkState StateOf(Entity who) => who.Walk ??= new WalkState();
    }
}
