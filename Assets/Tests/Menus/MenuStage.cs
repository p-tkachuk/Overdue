using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Holding;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The frame with made-up pages, "one" to "four" in the main menu and "first" to "fourth" in the party's, and the
    /// users. A story has begun, and a game is in progress. The pointer is where nothing is.
    /// </summary>
    internal sealed class MenuStage
    {
        /// <summary>The seconds of a frame, in which a bar always takes a step.</summary>
        public const float FRAME = 1f / 64f;

        public MenuStage(bool hasBegun = true)
        {
            Asked = new MenuAsked(Log);
            Painter = new MenuPainter();
            Board = new MenuBoard(Pointer, Painter);
            Answers = new MenuBoard(Pointer, Painter);
            Main = new[] { "one", "two", "three", "four" }.Select(name => new MadePage(name, Log)).ToArray();
            Party = new[] { "first", "second", "third", "fourth" }.Select(name => new MadePage(name, Log)).ToArray();
            Users = new MadePage("users", Log, 80, 300);
            Menu = new MenuFrame(
                Main, Users, Party, Board, Answers, Painter, Painter, new MenuTexts(), Asked, Asked, Asked, Asked,
                Console, Holds, Clock, () => IsAnswerWanted);
            PointAway();
            if (hasBegun)
            {
                Menu.Begin(Story);
            }
        }

        /// <summary>What was asked of the pages and of the rest of the program, in its order.</summary>
        public List<string> Log { get; } = new List<string>();

        public MenuFrame Menu { get; }

        public MadePage[] Main { get; }

        public MadePage[] Party { get; }

        public MadePage Users { get; }

        public MenuAsked Asked { get; }

        public MenuPainter Painter { get; }

        public MenuBoard Board { get; }

        /// <summary>The board of a question.</summary>
        public MenuBoard Answers { get; }

        public MenuConsole Console { get; } = new MenuConsole();

        public Holds Holds { get; } = new Holds();

        public Clock Clock { get; } = new Clock();

        public Pointer Pointer { get; } = new Pointer();

        public Story Story { get; } = new Story();

        public bool IsAnswerWanted { get; set; }

        /// <summary>The line of help as it is now; "-" for none.</summary>
        public string Help => Paint().Last().Split(' ')[2..].Aggregate((all, word) => all + " " + word)
            .Replace(" (255 255 0 255)", string.Empty);

        /// <summary>A menu that is open, with its page shown and nothing in the list.</summary>
        public static MenuStage Shown(string line = "mainmenu")
        {
            var stage = new MenuStage();
            stage.Line(line);
            stage.Arrive();
            stage.Log.Clear();
            return stage;
        }

        public void Line(string line) => Console.Run(line);

        public void Frames(int count, float seconds = FRAME)
        {
            for (; count > 0; count--)
            {
                Clock.Advance(seconds, true, true);
                Menu.Frame();
            }
        }

        /// <summary>Frames enough for each ride there is, back and out.</summary>
        public void Arrive() => Frames(45);

        public void PointAway() => Pointer.Place = new Vector2(630f, 20f);

        /// <summary>Points at a control, for one frame.</summary>
        public void Point(Control control)
        {
            Pointer.Place = new Vector2(control.X + 1, control.Y + 1);
            Frames(1);
        }

        /// <summary>Clicks on a control, in two frames.</summary>
        public void Click(Control control)
        {
            Point(control);
            Pointer.Buttons = 1;
            Frames(1);
            Pointer.Buttons = 0;
        }

        public void Press(string key, HeldKeys held = HeldKeys.None) => Menu.Press(key, held);

        public PushButton Bar(string text) => Board.Button(text);

        /// <summary>All that is painted, one line for each thing.</summary>
        public string[] Paint() => Painter.Read(Menu.Paint);
    }
}
