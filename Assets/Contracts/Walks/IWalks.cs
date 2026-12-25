using Overdue.Levels;
using Overdue.Movers;

namespace Overdue.Walks
{
    /// <summary>
    /// How those walk whom ticks move: along the paths of a map, or where a dialog, a talk or a battle sends them. Kept
    /// by the part Walks, one for the program; asked by Play.
    /// </summary>
    public interface IWalks
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. Who has a path in it is put where he begins, has a
        /// <see cref="WalkState"/> then and is taken by <see cref="Driver.Walk"/>. Nobody has walked yet.
        /// </summary>
        /// <param name="movers">The movers of the same level, which are told what the walkers use and touch.</param>
        IWalksRun Enter(Level level, IMoversRun movers);
    }

    /// <summary>The walkers of one level. It is dropped with the level.</summary>
    public interface IWalksRun
    {
        /// <summary>
        /// One tick of somebody whom <see cref="Driver.Walk"/> drives. Asked for each of them once in every tick, in
        /// the order of their numbers, after <see cref="Level.Ticks"/> has gone up.
        /// </summary>
        void Tick(Entity who);

        /// <summary>
        /// The leader has run into somebody or something: who can walk gets out of his way a little. Asked by Play in
        /// every frame for each that the leader's walk has met, whoever drives it.
        /// </summary>
        /// <param name="met">Anything in the level.</param>
        /// <param name="by">Who has run into it.</param>
        void Push(Entity met, Entity by);
    }
}
