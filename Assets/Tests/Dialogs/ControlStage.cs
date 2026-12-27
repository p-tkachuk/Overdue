using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// Dialogs that make controls and draw, with their windows and all else round them made up. The font "plain" has
    /// letters 5 wide and 9 high. Pictures: "game/a.tga", "game/b.tga" and "graphics/c.tga", 24 by 12,
    /// "game/moves.atd", which moves, and the pointer's own.
    /// </summary>
    internal sealed class ControlStage
    {
        public const string FONT = "plain";

        /// <summary>The pointer's own picture, as <see cref="Painted"/> has it.</summary>
        public const string POINTER = "mouse_cursor";

        /// <summary>The flags of a window that has no box and shows its text at once.</summary>
        public const uint PLAIN = 6;

        private const string FIRST = "1:1";

        public ControlStage()
        {
            Shelf.AddFont(FONT, 5, 9);
            Shelf.AddFont(Control.USUAL_FONT, 7, 9);
            foreach (string path in new[] { "game/a.tga", "game/b.tga", "graphics/c.tga" })
            {
                Shelf.Add(path, 24, 12);
            }

            Shelf.Add("game/moves.atd", 24, 12, true);
            Shelf.Add("graphics/" + POINTER, 32, 32);
            Painter = PaintingUnderTest.Painter(Shelf, new Dice(1));
            Board = PaintingUnderTest.Board(
                Painter, Dialogs.Pointer, Dialogs.Clock, place => Dialogs.Pointer.Place = place);
            Windows = WindowsUnderTest.Windows(Painter, Dialogs, Dialogs.Holds, Dialogs.Pointer, Board);
            Controls = WindowsUnderTest.Controls(
                Dialogs.Commands, Board, Windows, Painter, Dialogs, Dialogs.Clock);
            Dialogs.Pointer.Place = new Vector2(-50f, -50f);
        }

        public DialogStage Dialogs { get; } = new DialogStage();

        public PictureShelf Shelf { get; } = new PictureShelf();

        public IPainter Painter { get; }

        public IControlBoard Board { get; }

        public IDialogWindows Windows { get; }

        public IDialogControls Controls { get; }

        /// <summary>Adds an entry of command lines to the level's file, before the level is entered.</summary>
        public ControlStage With(string entry, params string[] lines)
        {
            Dialogs.Level.Switch(entry, lines.Select(Command.Line).ToArray());
            return this;
        }

        /// <summary>
        /// Adds a window without a frame and a box, whose text is all there at once. Its body is its number.
        /// </summary>
        /// <param name="always">The entry that it runs in every frame; null for none.</param>
        public ControlStage WithWindow(
            string entry, int left, int top, int width, int height, string always = null, uint flags = PLAIN)
        {
            var records = new List<DialogFile.Act<System.IO.BinaryWriter>>
            {
                Record.Place(left, top, width, height), Record.Style("NULL"), Record.Font(FONT), Record.Flags(flags),
                Record.Body(entry.Replace(":", "")),
            };
            if (always != null)
            {
                records.Add(Record.Always(always));
            }

            Dialogs.Level.Window(entry, records.ToArray());
            return this;
        }

        /// <summary>Enters the level and runs these lines.</summary>
        public ControlStage Start(params string[] lines)
        {
            With(FIRST, lines);
            Dialogs.Enter();
            Windows.Begin(Dialogs.Story, Dialogs.Run);
            Controls.Begin(Dialogs.Run);
            Dialogs.Do(FIRST);
            return this;
        }

        /// <summary>One frame of the whole.</summary>
        public Painted Frame(int milliseconds = 20)
        {
            Dialogs.Clock.Advance(milliseconds / 1000f, false, false);
            Dialogs.Story.Played += milliseconds;
            Painter.Advance(milliseconds / 1000f);
            Controls.Frame();
            Windows.Frame();
            Dialogs.Run.Frame();
            return Paint();
        }

        public Painted Paint()
        {
            var painted = new Painted(Shelf);
            Windows.Paint(painted.Cutouts);
            return painted;
        }

        /// <summary>The picture that the pointer has now; empty for none.</summary>
        public string Pointer()
        {
            var painted = new Painted(Shelf);
            Windows.PaintPointer(painted.Cutouts);
            return painted.Order;
        }

        public Painted Point(float x, float y)
        {
            Dialogs.Pointer.Place = new Vector2(x, y);
            return Frame();
        }

        /// <summary>The button of the mouse goes down there.</summary>
        public Painted Down(float x, float y)
        {
            Dialogs.Pointer.Buttons = 1;
            return Point(x, y);
        }

        /// <summary>It goes up where the pointer is.</summary>
        public Painted Up()
        {
            Dialogs.Pointer.Buttons = 0;
            return Frame();
        }

        public Holder WhoHasThePointer => Dialogs.Holds.Of(Things.Pointer);
    }
}
