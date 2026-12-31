using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Walks;

namespace Overdue.Talks
{
    /// <summary>What people do who talk to each other, while a window is open and after it.</summary>
    public sealed class TalkSystem : ITalks
    {
        private const string STOP = "AI_TalkStop";

        private readonly Holds holds;

        // Null while there is no level.
        private LevelTalks talks;

        /// <param name="dialogs">The table of the commands of dialogs.</param>
        public TalkSystem(Holds holds, ICommands dialogs)
        {
            this.holds = holds;
            dialogs.Add(STOP, call => talks?.Stop(call.Text(0)));
        }

        /// <inheritdoc/>
        public ITalksRun Enter(Level level, IWalksRun walks, ILeaderAheadRun ahead)
        {
            talks = new LevelTalks(level, holds, new Names(level, ahead));
            talks.GoOn();
            return new TalkTicks(level, walks, holds);
        }

        /// <inheritdoc/>
        public void Leave() => talks = null;

        /// <inheritdoc/>
        public void Begin(int window, WindowTalk talk) => talks?.Begin(talk);

        /// <inheritdoc/>
        public void End(int window, WindowTalk talk) => talks?.End(talk);

        /// <summary>Does nothing: where a talk is seen from is what <see cref="TalkView"/> knows.</summary>
        public void Look(int window, WindowTalk talk, WindowView view)
        {
        }

        /// <summary>Does nothing, as <see cref="Look"/>.</summary>
        public void LookBack(int window, WindowView view)
        {
        }
    }
}
