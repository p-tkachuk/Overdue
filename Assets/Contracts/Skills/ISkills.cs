using System.Collections.Generic;
using Overdue.Dialogs;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Skills
{
    /// <summary>
    /// What the party picks up, opens and harvests: the things that lie about in a level, its chests, the nests of bugs
    /// and the flowers. With it come the commands that the skills and the small games need in the dialogs. Kept by the
    /// part Skills, one for the program; asked by Play. It adds its commands to the tables as it is made. While no
    /// level is entered, they do nothing.
    /// </summary>
    public interface ISkills
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. Asked when everybody is in it, before its first entry
        /// runs.
        /// </summary>
        /// <param name="ahead">What the player points at in the same level.</param>
        ISkillsRun Enter(Level level, Story story, IDialogsRun dialogs, IWalksRun walks, ILeaderAheadRun ahead);

        /// <summary>
        /// The level is left. What was going on is over, and nobody is held for it any more. Nothing happens when no
        /// level was entered.
        /// </summary>
        void Leave();
    }

    /// <summary>The same in one level. It is dropped with the level.</summary>
    public interface ISkillsRun
    {
        /// <summary>
        /// The player has chosen something to pick up, or a chest to open: the leader goes there and takes it. Asked by
        /// Play for <see cref="Asking.IRequests.PickUp"/>.
        /// </summary>
        void PickUp(Entity thing);

        /// <summary>One tick, after all who walk by ticks have had theirs.</summary>
        void Tick();

        /// <summary>One frame, after the dialogs' and before the leader's.</summary>
        void Frame();

        /// <summary>Adds the lines that say what was found. They lie over the windows of the dialogs.</summary>
        void Paint(List<Cutout> to);
    }
}
