using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Talks;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// What the windows of the dialogs have done in the level: those who talk turn to each other, and the talk is seen
    /// from where the window wants it. Two parts share that, which know nothing of each other.
    /// </summary>
    internal sealed class TalkTurn : IActing
    {
        private readonly ITalks talks;
        private readonly ITalkView view;

        // Null while there is no level.
        private ITalkViewRun seeing;

        /// <param name="lens">The one that the view of the leader has.</param>
        public TalkTurn(
            Parts parts, ITalks talks, Clock clock, Holds holds, Views views, Pointer pointer, ILens lens)
        {
            this.talks = talks;
            view = new TalkView(
                parts.Files, clock, holds, views, pointer, lens, parts.DialogCommands, parts.ConsoleCommands);
        }

        public void Begin(int window, WindowTalk talk) => talks.Begin(window, talk);

        public void End(int window, WindowTalk talk) => talks.End(window, talk);

        public void Look(int window, WindowTalk talk, WindowView wanted) => view.Look(talk, wanted);

        public void LookBack(int window, WindowView wanted) => view.LookBack();

        /// <summary>To be asked when the leader is there, and before any entry of the dialogs runs.</summary>
        public void Enter(Level level, LeaderTurn leader) => seeing = view.Enter(level, leader.View, leader.Ahead);

        /// <summary>To be asked when the windows of the dialogs are closed, as they give the view back.</summary>
        public void Leave()
        {
            view.Leave();
            seeing = null;
        }

        /// <summary>One frame, between that of the dialogs and that of the leader.</summary>
        public void Frame() => seeing.Frame();
    }
}
