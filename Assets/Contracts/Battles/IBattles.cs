using Overdue.Dialogs;
using Overdue.Levels;
using Overdue.Orders;
using Overdue.Stories;
using Overdue.Walks;

namespace Overdue.Battles
{
    /// <summary>
    /// The battles of the game. Kept by the part Battles, one for the program; asked by Play.
    /// </summary>
    public interface IBattles
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, after the parts whose runs it gets, and before the first
        /// entry of its dialogs runs.
        /// </summary>
        /// <param name="dialogs">Those of the story.</param>
        /// <param name="walks">Those of this level, as is the next.</param>
        IBattlesRun Enter(Level level, Story story, IDialogsRun dialogs, IWalksRun walks, IOrdersRun orders);
    }

    /// <summary>
    /// The battles of one level. It is dropped with the level, and a battle that goes on then is no more: nobody has
    /// won it, and <see cref="Leave"/> gives back what it has taken.
    /// </summary>
    public interface IBattlesRun
    {
        /// <summary>
        /// The one that goes on, from the moment in which it begins; null for none. The scene that shows its end
        /// belongs to it, the pages behind that (<see cref="IBattleResults"/>) do not.
        /// </summary>
        Battle Current { get; }

        /// <summary>Begins a battle. Nothing happens, and it is logged, while another goes on.</summary>
        /// <param name="words">Its number, and who has the better start, as a dialog writes them.</param>
        /// <returns>
        /// Whether it has begun; it can be over again by then. Not when there is no such battle, or when it was fought
        /// already; then nobody has won it either.
        /// </returns>
        bool Begin(string words);

        /// <summary>
        /// One tick, after <see cref="Level.Ticks"/> has gone up, for all who fight: who falls, whether it is decided,
        /// and whose turn is next. After the talks and before the scenes, which show what it begins.
        /// </summary>
        void Tick();

        /// <summary>
        /// One frame, of the length of the clock's time, in which gauges fill, effects work and its view goes on. After
        /// the scenes' and before anybody chooses whose view is shown.
        /// </summary>
        void Frame();

        /// <summary>
        /// The level is left, after the dialogs have left it and before the scenes do. No battle can begin any more.
        /// </summary>
        void Leave();
    }
}
