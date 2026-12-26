using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// What the shooting games in the dialogs are made of: where things show in the picture, what somebody points at,
    /// what flies, and what happens when two meet. Kept by the part Orders, one for the program; asked by Play.
    /// </summary>
    /// <remarks>
    /// It adds its commands to the table of the dialogs once, when it is made. They go to the level that was entered
    /// last. While there is none they do nothing.
    /// </remarks>
    public interface IAimOrders
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, after the parts that move what is in it, and before the
        /// first entry of its dialogs runs. Who flies in a save goes on.
        /// </summary>
        /// <param name="story">The one that is played, whose pairs of classes count.</param>
        IAimOrdersRun Enter(Level level, Story story);

        /// <summary>
        /// Leaves the level, after the dialogs have left it. Nothing happens when no level was entered.
        /// </summary>
        void Leave();
    }

    /// <summary>The same in one level. It is dropped with the level.</summary>
    public interface IAimOrdersRun
    {
        /// <summary>
        /// One tick of somebody whom <see cref="Driver.Flight"/> drives. Asked for each of them once in every tick, in
        /// the order of their numbers, after <see cref="Level.Ticks"/> has gone up.
        /// </summary>
        void Tick(Entity entity);

        /// <summary>
        /// Two have run into each other: runs the entries of the dialogs that wait for their classes
        /// (<see cref="Story.Pairs"/>). Asked by Play in every frame for the leader and each whom he has met. For who
        /// flies nobody has to ask.
        /// </summary>
        /// <param name="one">
        /// In any order. After an entry either may be gone from the level.
        /// </param>
        void Meet(Entity one, Entity other);
    }
}
