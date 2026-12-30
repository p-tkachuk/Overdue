using System.Collections.Generic;
using System.Linq;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a frame that is about the dialogs: the player clicks in their windows, their entries run, and what
    /// is open is painted.
    /// </summary>
    internal sealed class DialogTurn
    {
        private const WindowTraits TAKES_NOTHING = WindowTraits.Aside | WindowTraits.Subtitle;

        // The word of a map's world that names the entry with which the map begins.
        private const string FIRST_ENTRY = "sequence";
        private const int MILLISECONDS = 1000;

        private readonly IDialogs dialogs;
        private readonly IPainter painter;
        private readonly IControlBoard board;
        private readonly IDialogWindows windows;
        private readonly IDialogControls controls;
        private readonly DrawingWatch drawing;
        private readonly Clock clock;
        private readonly Holds holds;

        // Both null before the first story.
        private IDialogsRun running;
        private Story story;

        // What has been played beyond the last whole millisecond, in milliseconds.
        private double rest;

        // Whether the story is one of a save whose level nobody has entered yet, so that its windows go on.
        private bool isTakenUp;

        /// <param name="acting">Those who talk in the windows.</param>
        public DialogTurn(
            Parts parts, IMachine machine, Clock clock, Holds holds, Pointer pointer, Choices choices, IActing acting)
        {
            this.clock = clock;
            this.holds = holds;
            dialogs = new DialogSystem(
                parts.Files, parts.Settings, parts.Console, parts.DialogCommands, parts.ConsoleCommands,
                acting, parts.Dice, clock, holds, pointer, choices, parts.Log);
            painter = new Painter(parts.Pictures, parts.TracedLetters, choices, parts.Dice);
            board = new ControlBoard(painter, pointer, clock, machine.MovePointer, choices);
            windows = new DialogWindows(painter, parts.Settings, holds, pointer, board);
            drawing = new DrawingWatch(parts.DialogCommands);
            controls = new DialogControls(drawing, board, windows, painter, parts.Files, clock);
        }

        /// <summary>Paints all that is painted over a level, so that all of it has the same letters.</summary>
        public IPainter Painter => painter;

        /// <summary>For who looks into its files.</summary>
        public IDialogs Dialogs => dialogs;

        /// <summary>The dialogs of the story; null before the first one.</summary>
        public IDialogsRun Running => running;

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
            windows.Begin(savedStory, running);
            controls.Begin(running);
            rest = 0;
            isTakenUp = true;
        }

        /// <summary>
        /// Another level comes than the one that the save was in. What the save has of that one is dropped, if nobody
        /// has entered it.
        /// </summary>
        public void GiveUpSavedLevel()
        {
            if (!isTakenUp)
            {
                return;
            }

            isTakenUp = false;
            story.Variables.ForgetLevel();
            story.Open.Files.Clear();
            for (int place = 0; place < OpenDialogs.PLACES; place++)
            {
                story.Open.Put(place, default);
            }
        }

        /// <summary>Whether a window is open that takes something of the player's.</summary>
        public bool IsAnswerWanted() =>
            running != null && running.Pages().Any(page => (page.Traits & TAKES_NOTHING) == 0);

        /// <summary>Whether the dialogs drew pictures by themselves in the frame before, as small games do.</summary>
        public bool HasDrawn => drawing.HasDrawn;

        /// <summary>The number of a variable; 0 before the first story.</summary>
        public float Number(string name) => (float)(running?.Number(name) ?? 0);

        /// <returns>False when there is no such entry.</returns>
        public bool Run(string entry) => running != null && running.Run(entry);

        /// <summary>Runs an entry with somebody whom the player has chosen in this frame.</summary>
        /// <returns>False when there is no such entry.</returns>
        public bool Talk(Entity with, string entry)
        {
            if (running == null)
            {
                return false;
            }

            running.PointedAt = with.Number;
            return running.Run(entry);
        }

        /// <summary>
        /// Closes the windows, which can still ask for something in the level, and forgets what is only the level's.
        /// </summary>
        /// <param name="isStoryOver">
        /// Whether another story follows. Then the windows ask for nothing any more, as it would come into that one.
        /// </param>
        public void Leave(bool isStoryOver)
        {
            if (!isStoryOver)
            {
                running?.Leave();
            }

            // Last, as what runs while a window closes can still make some.
            controls.Leave();
        }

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

        /// <summary>
        /// The player points and clicks in the windows and their controls. Asked first in every frame, also without a
        /// level.
        /// </summary>
        public void Point()
        {
            // A menu stops the time, but its own pictures move.
            painter.Advance(holds.Of(Things.Time) == Holder.Menu ? clock.RealSeconds : clock.Seconds);
            controls.Frame();
            windows.Frame();
        }

        /// <summary>A key goes down that no menu and no tool has.</summary>
        /// <returns>Whether a control takes it. Then it is for nobody else.</returns>
        public bool Press(string key) => board.Press(key);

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
            drawing.Frame();
            if (holds.Of(Things.Keys) < Holder.Menu)
            {
                running.Frame();
            }
        }

        /// <summary>
        /// Adds the open windows and their controls, and over them the pointer while they have it. Asked last
        /// in a frame of a level.
        /// </summary>
        public void Paint(List<Cutout> to)
        {
            windows.Paint(to);
            windows.PaintPointer(to);
        }
    }
}
