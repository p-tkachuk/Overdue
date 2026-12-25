using Overdue.Levels;

namespace Overdue.Movers
{
    /// <summary>Doors, lifts, trains and all that sets them off. Kept by the part Movers; asked by Play.</summary>
    public interface IMovers
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. What moves by itself has a <see cref="Motion"/> then and
        /// is taken by <see cref="Driver.Mover"/>. Nothing has moved yet.
        /// </summary>
        IMoversRun Enter(Level level);
    }
}
