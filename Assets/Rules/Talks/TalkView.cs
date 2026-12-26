using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Files;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Talks
{
    /// <summary>Where a talk is seen from.</summary>
    public sealed class TalkView : ITalkView
    {
        private readonly ViewProgram program;
        private readonly ViewWindows windows;

        // Null while there is no level.
        private TalkViewRun run;

        /// <param name="lens">The angle of view, which this view shares with the walking one.</param>
        /// <param name="dialogs">The table of the commands of dialogs.</param>
        /// <param name="console">That of the console's.</param>
        public TalkView(
            IGameFiles files, Clock clock, Holds holds, Views views, Pointer pointer, ILens lens, ICommands dialogs,
            ICommands console)
        {
            program = new ViewProgram(clock, holds, views, pointer, lens);
            windows = new ViewWindows(new ViewKinds(files));
            new TalkViewLines(() => run).AddTo(dialogs, console);
        }

        /// <inheritdoc/>
        public ITalkViewRun Enter(Level level, ILeaderViewRun leaderView, ILeaderAheadRun ahead)
        {
            Leave();
            run = new TalkViewRun(program, level, leaderView, ahead, windows);
            return run;
        }

        /// <inheritdoc/>
        public void Leave()
        {
            run?.Leave();
            run = null;
        }

        /// <inheritdoc/>
        public void Look(WindowTalk talk, WindowView view) => run?.Look(talk, view);

        /// <inheritdoc/>
        public void LookBack() => run?.Restore();
    }
}
