using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a frame that is about the dialogs: their entries run, and their windows go on. As nobody draws the
    /// windows yet, nobody could close one either, so none of them holds the leader.
    /// </summary>
    internal sealed class DialogTurn
    {
        // The word of a map's world that names the entry with which the map begins.
        private const string FIRST_ENTRY = "sequence";
        private const int MILLISECONDS = 1000;

        private readonly IDialogs dialogs;
        private readonly Clock clock;
        private readonly Holds holds;

        // Both null before the first story.
        private IDialogsRun running;
        private Story story;

        // What has been played beyond the last whole millisecond, in milliseconds.
        private double rest;

        // Whether the story is one of a save whose level nobody has entered yet, so that its windows go on.
        private bool isTakenUp;

        public DialogTurn(Parts parts, Clock clock, Holds holds, Pointer pointer, Choices choices)
        {
            this.clock = clock;
            this.holds = holds;
            dialogs = new DialogSystem(
                parts.Files, parts.Settings, parts.Console, parts.DialogCommands, parts.ConsoleCommands,
                new NobodyActs(), parts.Dice, clock, holds, pointer, choices, parts.Log);
        }

        /// <summary>A new game begins.</summary>
        public void Begin(Story newStory)
        {
            TakeUp(newStory);
            isTakenUp = false;
            running.SetUp();
        }

        /// <summary>A save goes on, in the level that is entered next.</summary>
        public void TakeUp(Story savedStory)
        {
            story = savedStory;
            running = dialogs.Begin(savedStory);
            rest = 0;
            isTakenUp = true;
        }

        /// <summary>The number of a variable; 0 before the first story.</summary>
        public float Number(string name) => (float)(running?.Number(name) ?? 0);

        /// <returns>False when there is no such entry.</returns>
        public bool Run(string entry) => running != null && running.Run(entry);

        /// <summary>
        /// Closes the windows, which can still ask for something in the level, and forgets what is only the level's.
        /// </summary>
        public void Leave() => running?.Leave();

        /// <summary>Reads what the level has. To be asked before the lines run that the level before has left.</summary>
        /// <returns>The entry to run when everybody is in the level; null for none.</returns>
        public string Enter(Level level)
        {
            if (running == null)
            {
                return null;
            }

            if (isTakenUp)
            {
                isTakenUp = false;
                running.Continue(level.Map.Name);
                return null;
            }

            running.Enter(level.Map.Name);
            Entity world = level.Find(0);
            return world?.Words != null && world.Words.TryGetValue(FIRST_ENTRY, out string entry) ? entry : null;
        }

        /// <summary>One frame of a level.</summary>
        /// <param name="pointedAt">What the player pointed at last; null for nothing.</param>
        public void Frame(Entity pointedAt)
        {
            if (running == null)
            {
                return;
            }

            rest += clock.Seconds * (double)MILLISECONDS;
            long whole = (long)rest;
            rest -= whole;
            story.Played += whole;
            running.PointedAt = pointedAt?.Number ?? 0;
            if (holds.Of(Things.Keys) < Holder.Menu)
            {
                running.Frame();
            }

            holds.LetGo(Holder.Talk, Things.Leader);
        }

        // Until the part Talks is there.
        private sealed class NobodyActs : IActing
        {
            public void Begin(int window, WindowTalk talk)
            {
            }

            public void End(int window, WindowTalk talk)
            {
            }

            public void Look(int window, WindowTalk talk, WindowView view)
            {
            }

            public void LookBack(int window, WindowView view)
            {
            }
        }
    }
}
