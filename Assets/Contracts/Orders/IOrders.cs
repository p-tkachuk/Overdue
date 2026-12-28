using Overdue.Leading;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>
    /// What dialogs, and a few lines of the console, tell the characters and things of a level: to come, to go, to
    /// turn, to play something, to look otherwise; and who of the party is in the level, leads it and walks behind.
    /// Kept by the part Orders, one for the program; asked by Play.
    /// </summary>
    /// <remarks>
    /// It adds its commands to the tables of the dialogs and of the console once, when it is made. They go to the level
    /// that was entered last. While there is none there is nobody whom a command could find.
    /// </remarks>
    public interface IOrders
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, after the parts that move and show what is in it, and
        /// before the first entry of its dialogs runs. Then the party of the story stands in it, behind the leader,
        /// whom the level has already.
        /// </summary>
        /// <param name="story">The one that is played. A level that is only looked at gets a new one.</param>
        /// <param name="isNew">Whether the level was just made from its map. False for one of a save.</param>
        /// <param name="movers">Those of the same level, as are the next two.</param>
        /// <param name="view">Where the leader is seen from, which turns with him when he is turned.</param>
        IOrdersRun Enter(
            Level level, Story story, bool isNew, IMoversRun movers, IWalksRun walks, ILeaderViewRun view);

        /// <summary>
        /// Leaves the level, after the dialogs have left it. Entries that waited for something in it do not run any
        /// more, and the parties that waited in it are no more: the story has its one party again. So who leads into
        /// the next level can only be asked after this. Nothing happens when no level was entered.
        /// </summary>
        void Leave();

        /// <summary>
        /// The party of a story is one again, as after <see cref="Leave"/>. For a story out of a save without a level.
        /// Such a save is written on the way from one level to the next, and can have parties that wait. Asked by Play
        /// between two levels, before it asks who leads into the next one.
        /// </summary>
        void EndSplit(Story story);
    }

    /// <summary>The orders of one level. It is dropped with the level.</summary>
    public interface IOrdersRun
    {
        /// <summary>
        /// Runs the entries of the dialogs that waited until somebody has done what he was told, or has played what he
        /// was told. Then whoever walks behind somebody is seen, or not, as that one is. Asked by Play once a frame,
        /// after the tick if there was one, and before the dialogs.
        /// </summary>
        void Frame();

        /// <summary>
        /// The others drop what they do and walk behind the leader, each in his place. For the part Battles, which has
        /// moved them about.
        /// </summary>
        void LineUp();
    }
}
