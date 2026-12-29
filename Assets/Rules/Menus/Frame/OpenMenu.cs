using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Menus
{
    /// <summary>
    /// A menu from its opening until it closes, and what its pages ask. It has all its parts work in their order in
    /// each frame, and paint.
    /// </summary>
    internal sealed class OpenMenu : IMenuDesk
    {
        private const string FANCY = "usefancy2dgraphics", BACK = "gameflow/joeyproc/iform_menu.atd";
        private const string FONT = "_standardthin";

        // Where the pictures of the frame are.
        private const int LEFT = 2, TOP = 29, FACE_TOP = 139, FOOT_LEFT = 11, FOOT_TOP = 252;

        private static readonly Vector4 BLACK = new Vector4(0f, 0f, 0f, 1f);
        private static readonly Vector4 YELLOW = new Vector4(1f, 1f, 0f, 1f);

        private readonly MenuKind kind;
        private readonly MenuTools tools;
        private readonly MenuBars bars;
        private readonly MenuPages pages;
        private readonly QuestionBox box;
        private readonly MenuPointing pointing;
        private readonly MenuNotice notice = new MenuNotice();
        private readonly MenuWalk walk;
        private readonly MenuKeys keys;
        private readonly Action[] steps;
        private bool hasEnded;

        /// <param name="close">Closes this menu, and then does what it is given; null for nothing.</param>
        /// <param name="openOther">Opens the other menu, when this one is closed.</param>
        public OpenMenu(
            MenuKind kind, MenuTools tools, Story story, SaveHindrance whyNotSave, Action<Action> close,
            Action openOther)
        {
            this.kind = kind;
            this.tools = tools;
            Story = story;
            WhyNotSave = whyNotSave;
            bars = new MenuBars(kind, tools, whyNotSave != SaveHindrance.NoGame);
            pages = new MenuPages(kind, tools, bars, close, openOther);
            box = new QuestionBox(tools);
            pointing = new MenuPointing(tools, box);
            walk = new MenuWalk(tools.Board, kind.Users, bars, pages);
            keys = new MenuKeys(tools.Board, kind.Users, box, pages, walk);
            steps = new Action[]
            {
                WorkBoards, Point, () => box.Frame(tools.Clock.RealSeconds), () => pages.Shown?.Frame(),
                () => kind.Users?.Frame(), () => pages.Ride(tools.Clock.RealSeconds), PassNotice,
            };
        }

        public Story Story { get; }

        public SaveHindrance WhyNotSave { get; }

        public IControlBoard Board => tools.Board;

        public bool IsUserFixed { get; set; }

        public bool HasSaved { get; set; }

        /// <summary>Tells the pages that it opens, and has the bar of the first one ride out.</summary>
        /// <param name="page">Its number, from 0.</param>
        /// <param name="item">Which of its parts is wanted; 0 for none in particular.</param>
        public void Begin(int page, int item)
        {
            kind.Users?.Open(this);
            foreach (IMenuPage one in kind.Pages)
            {
                one.Open(this);
            }

            bars.Name();
            kind.Users?.Show(0);
            if (!hasEnded)
            {
                pages.Begin(page, item);
            }
        }

        /// <summary>
        /// Hides what is shown, and then tells all its pages that it has closed. Nothing of it is asked any more.
        /// </summary>
        public void End()
        {
            hasEnded = true;
            pages.Hide();
            kind.Users?.Hide();
            box.Drop();
            tools.Board.Clear();
            tools.QuestionBoard.Clear();
            foreach (IMenuPage one in kind.Pages)
            {
                one.Close();
            }

            kind.Users?.Close();
        }

        public void Press(string key, HeldKeys held) => keys.Press(key, held);

        public void Type(char letter) => keys.Type(letter);

        /// <summary>One frame. It stops where the menu closes, which can happen in each of its steps.</summary>
        public void Frame()
        {
            foreach (Action step in steps)
            {
                step();
                if (hasEnded)
                {
                    return;
                }
            }

            keys.EndFrame();
            walk.EndFrame();
        }

        public bool GoToNextBar() => walk.GoToNextBar();

        public void Say(string text, float seconds)
        {
            if (seconds > 0f)
            {
                notice.Begin(text, seconds);
            }
            else
            {
                notice.End();
                pointing.TellAnew();
            }
        }

        public void Ask(Question question) => box.Ask(question);

        public void Catch(Action<string> caught) => keys.Catch(caught);

        public void Close(Action then) => pages.Close(then);

        public void Paint(List<Cutout> to)
        {
            to.Add(Cutout.OverAll(BLACK));
            if (tools.Settings.Number(FANCY) != 0f)
            {
                int first = to.Count;
                var screen = new Vector2(Cutout.SCREEN_WIDTH, Cutout.SCREEN_HEIGHT);
                tools.Painter.Picture(to, BACK, Vector2.Zero, screen, Vector4.One);
                Cutout.Send(to, first, WindowSides.All);
            }

            pages.PaintWay(to);
            tools.Paint(to, "fs_top", LEFT, TOP);
            tools.Paint(to, "fs_fatface", LEFT, FACE_TOP);
            pages.Shown?.PaintUnder(to);
            kind.Users?.PaintUnder(to);
            tools.Board.Paint(to);
            if (!pages.HidesFoot)
            {
                tools.Paint(to, "fs_botumparts", FOOT_LEFT, FOOT_TOP);
            }

            pages.Shown?.PaintOver(to);
            kind.Users?.PaintOver(to);
            box.Paint(to);
            tools.Panels.HelpLine(to, FONT, notice.IsThere ? notice.Text : pointing.Help, YELLOW);
        }

        // The board of the answers comes first, as a click on the other one can close the menu.
        private void WorkBoards()
        {
            bars.CheckOther();
            tools.QuestionBoard.Frame(box.HasAnswers);
            tools.Board.Frame(!box.IsThere && !keys.AreCaught);
        }

        private void Point()
        {
            if (!keys.AreCaught && !walk.HasLedOut)
            {
                pointing.Look();
            }
        }

        private void PassNotice()
        {
            if (notice.Frame(tools.Clock.RealSeconds))
            {
                pointing.TellAnew();
            }
        }
    }
}
