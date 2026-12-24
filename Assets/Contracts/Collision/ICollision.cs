using Overdue.Levels;

namespace Overdue.Collision
{
    /// <summary>
    /// What is in the way. Kept by the part Collision, one for the program; asked by who makes a level.
    /// </summary>
    public interface ICollision
    {
        /// <summary>
        /// The space of a level, for as long as the level lasts. It takes the longest of all here, so it is asked for
        /// once, as the level is entered, and by who works on another thread, for a level of his own.
        /// </summary>
        ISpace Enter(Level level);
    }
}
