using Overdue.Dialogs;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Talks
{
    /// <summary>
    /// Those who talk to each other while a window of the dialogs is open: they turn to each other, play something, and
    /// go on afterwards. Kept by the part Talks, one for the program; asked by Play, and as <see cref="IActing"/> by
    /// the part Dialogs. All is asked from the thread that the level runs on.
    /// </summary>
    public interface ITalks : IActing
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, in which somebody may be talking already. To be asked
        /// before any entry runs in it.
        /// </summary>
        /// <param name="walks">The walkers of the same level.</param>
        /// <param name="ahead">Knows whom the player has chosen: <see cref="ILeaderAheadRun.PointedAt"/>.</param>
        ITalksRun Enter(Level level, IWalksRun walks, ILeaderAheadRun ahead);

        /// <summary>The level is left. What is asked from now on does nothing, until the next one is entered.</summary>
        void Leave();
    }

    /// <summary>The talks of one level. It is dropped with the level.</summary>
    public interface ITalksRun
    {
        /// <summary>
        /// One tick of all who talk or have just talked. Asked once in every tick, after <see cref="Level.Ticks"/> has
        /// gone up, and before anybody else is moved in it.
        /// </summary>
        void Tick();
    }
}
