using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>
    /// What dialogs, and a few lines of the console, tell the characters and things of a level: to come, to go, to turn,
    /// to play something, to look otherwise. Kept by the part Orders, one for the program; asked by Play.
    /// </summary>
    /// <remarks>
    /// It adds its commands to the tables of the dialogs and of the console once, when it is made. They go to the level
    /// that was entered last. While there is none there is nobody whom a command could find.
    /// </remarks>
    public interface IOrders
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, after the parts that move and show what is in it, and
        /// before the first entry of its dialogs runs.
        /// </summary>
        /// <param name="movers">Those of the same level, as are the next two.</param>
        /// <param name="view">Where the leader is seen from, which turns with him when he is turned.</param>
        IOrdersRun Enter(Level level, IMoversRun movers, IWalksRun walks, ILeaderViewRun view);

        /// <summary>
        /// Leaves the level, after the dialogs have left it. Entries that waited for something in it do not run any
        /// more. Nothing happens when no level was entered.
        /// </summary>
        void Leave();
    }

    /// <summary>The orders of one level. It is dropped with the level.</summary>
    public interface IOrdersRun
    {
        /// <summary>
        /// Runs the entries of the dialogs that waited until somebody has done what he was told, or has played what he
        /// was told. Asked by Play once a frame, after the tick if there was one, and before the dialogs.
        /// </summary>
        void Frame();
    }
}
