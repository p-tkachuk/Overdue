using Overdue.Levels;
using Overdue.Pictures;

namespace Overdue.Showing
{
    /// <summary>
    /// The level as it is seen. Kept by Unity/Levels, and in tests by one that is always ready; asked by Play.
    /// </summary>
    public interface ILevelView
    {
        /// <summary>Makes what drawing the level takes, for about so long. Asked again until it is done.</summary>
        /// <returns>Whether all of it is there.</returns>
        bool Prepare(Level level, float milliseconds);

        /// <summary>
        /// Shows the level that was prepared, as it stands now. Asked once a frame, before the camera draws; also while
        /// there is none, or not all of it is there. Then the picture is black, and only <see cref="Shown.Gamma"/>
        /// counts.
        /// </summary>
        /// <param name="share">How far the time is from the last tick to the next, from 0 to 1.</param>
        void Show(Shown shown, float share);

        /// <summary>
        /// Takes a picture of the level as it was shown last, without anything that lies over it and without the
        /// brightness that the player has chosen. It has all that is seen on a screen of 640 by 480, squeezed into its
        /// size. The window shows nothing of that.
        /// </summary>
        /// <returns>Black while there is no level.</returns>
        Picture Photograph(int width, int height);

        /// <summary>
        /// Lets go of the level, or of one that is still being prepared: nothing of it is drawn or kept any more.
        /// Without one it does nothing.
        /// </summary>
        void Drop();
    }
}
