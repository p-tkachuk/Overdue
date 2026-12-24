using Overdue.Levels;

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

        /// <summary>Shows a frame.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        void Show(Shown shown, float share);

        /// <summary>Lets go of the level.</summary>
        void Drop();
    }
}
