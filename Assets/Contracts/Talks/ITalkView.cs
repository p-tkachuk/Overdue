using Overdue.Dialogs;
using Overdue.Leading;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>
    /// Where a talk is seen from: round the one it is seen from, at the one who is looked at, with nothing in between.
    /// It takes the view for the windows that want one and for the lines of the dialogs that ask for it, and gives it
    /// back. Kept by the part Talks, one for the program; asked by Play, which hands on to it what the dialogs ask
    /// <see cref="IActing"/> for a view. All is asked from the thread that the level runs on.
    /// </summary>
    public interface ITalkView
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, whose <see cref="Level.Space"/> is there already. To be
        /// asked before any entry runs in it.
        /// </summary>
        /// <param name="leaderView">The walking view of the same level, from which this one takes over.</param>
        /// <param name="ahead">Knows whom the player has chosen: <see cref="ILeaderAheadRun.PointedAt"/>.</param>
        ITalkViewRun Enter(Level level, ILeaderViewRun leaderView, ILeaderAheadRun ahead);

        /// <summary>The level is left. What is asked from now on does nothing, until the next one is entered.</summary>
        void Leave();

        /// <summary>A window opens that wants a view of its own.</summary>
        /// <param name="talk">Null when nobody talks in it.</param>
        void Look(WindowTalk talk, WindowView view);

        /// <summary>A window closes that wanted one.</summary>
        void LookBack();
    }

    /// <summary>The view of a talk in one level. It is dropped with the level.</summary>
    public interface ITalkViewRun
    {
        /// <summary>
        /// One frame, of the clock's length: goes on to its place, and writes into <see cref="Showing.Views"/>, for
        /// <see cref="Holding.Holder.Talk"/>, where that is. Asked once in every frame, whoever has the view, after the
        /// dialogs' frame and before the leader's walk and view, which go on from here when it gives the view back.
        /// </summary>
        void Frame();
    }
}
