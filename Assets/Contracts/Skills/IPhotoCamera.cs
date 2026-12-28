using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Skills
{
    /// <summary>
    /// The photo camera that one of the party carries. A line of the console takes it out: then the player sees out of
    /// the leader's eyes, has other keys and a screen over the level, and takes photographs, which go into
    /// <see cref="Story.Photographs"/>. Kept by the part Skills, one for the program; asked by Play. It adds its
    /// commands to the tables as it is made. While no level is entered they do nothing, but for those with a <c>-</c>,
    /// which always count: a key can go up at any time.
    /// </summary>
    public interface IPhotoCamera
    {
        /// <summary>
        /// Takes up a level, before its first entry runs. If the camera was out in the level before, it still is.
        /// </summary>
        void Enter(Level level, Story story);

        /// <summary>
        /// The level is left. A photograph that was just being taken is not. Nothing happens when no level was entered.
        /// </summary>
        void Leave();

        /// <summary>One frame, before the level is shown.</summary>
        void Frame();

        /// <summary>
        /// Adds the screen of the camera; nothing while it is away. It lies over the level, and under the windows of
        /// the dialogs and all else.
        /// </summary>
        void Paint(List<Cutout> to);
    }
}
