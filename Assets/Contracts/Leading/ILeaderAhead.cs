using Overdue.Asking;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Showing;

namespace Overdue.Leading
{
    /// <summary>
    /// What the player points at while he walks the leader about, and what he chooses: somebody to talk to, a thing to
    /// use or to pick up. Kept by the part Leader, one for the program; asked by Play. What comes of a choice is for
    /// <see cref="IRequests"/> and the movers to say.
    /// </summary>
    public interface ILeaderAhead
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save. Who leads in it may change later, and there may be nobody.
        /// </summary>
        /// <param name="movers">The movers of the same level, which are told what he uses.</param>
        ILeaderAheadRun Enter(Level level, IMoversRun movers);
    }

    /// <summary>The same in one level. It is dropped with the level.</summary>
    public interface ILeaderAheadRun
    {
        /// <summary>
        /// Whether the player holds the key for the leader's skill, so that he chooses for that and not to talk. Set by
        /// whoever carries out the lines of that key; false as a level begins.
        /// </summary>
        bool IsForSkill { get; set; }

        /// <summary>
        /// The entity that was pointed at last, whether or not it can be chosen; null for none, and for the map itself.
        /// </summary>
        Entity PointedAt { get; }

        /// <summary>
        /// One frame: finds what the mouse points at, moves the <see cref="FloatingPointer"/> there, and lets a click
        /// choose it. Asked once a frame, after the leader's view.
        /// </summary>
        /// <param name="isTurning">
        /// Whether all that the mouse does turns the view, as when the leader walks: then there is no pointer.
        /// </param>
        void Frame(bool isTurning);
    }
}
