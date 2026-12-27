using System.Collections.Generic;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>
    /// What is seen while the next level is on its way. Kept by the part Flow, one for the program; asked by Play, from
    /// the frame in which a level is left for the next one until that one is there. How long that takes is not for this
    /// to say.
    /// </summary>
    public interface IWaitPicture
    {
        /// <summary>
        /// A level is on its way from now on. The first one of all is that with which the program begins.
        /// </summary>
        /// <param name="story">
        /// The one that goes on there. Its texts say where the player goes; those of the next map are in it already.
        /// Null when there is none.
        /// </param>
        /// <param name="isBetweenScenes">See <see cref="Journey.IsBetweenScenes"/>.</param>
        void Begin(Story story, bool isBetweenScenes);

        /// <summary>
        /// Adds the whole picture of this moment, which covers the window. Asked once in every frame of the wait; the
        /// first time in the frame in which it has begun.
        /// </summary>
        void Paint(List<Cutout> to);
    }
}
