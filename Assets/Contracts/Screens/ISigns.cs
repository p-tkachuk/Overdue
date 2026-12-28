using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// What the screen tells of by itself while the game goes on: a new goal of the party, and who has reached a new
    /// level. Kept by the part Screens, one for the program; asked by Play.
    /// </summary>
    public interface ISigns
    {
        /// <summary>Takes up a story, a new one or one of a save. What was shown of the one before is gone.</summary>
        void Begin(Story story);

        /// <summary>
        /// One frame of a level, of the clock's length, behind the dialogs. Not while a screen is, and not without a
        /// story.
        /// </summary>
        void Frame();

        /// <summary>Adds what is shown now, over the windows.</summary>
        void Paint(List<Cutout> to);
    }
}
