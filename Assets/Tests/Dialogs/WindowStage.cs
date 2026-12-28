using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The windows with everything round them made up. The pages are put in by hand, and what the player does with them
    /// is only noted: "choose 5 1", "go on 5". The font "plain" is what a window has here: letters 5 wide and 9 high,
    /// so that each goes 6 on and a line 10 down, and half a line is 5.
    /// </summary>
    internal sealed class WindowStage : IDialogsRun, ISettings
    {
        public const string FONT = "plain";

        public const string FRAME = "wood";

        /// <summary>The mark before a choice, and before the one under the pointer.</summary>
        public const char MARK = (char)10;

        public const char MARK_POINTED_AT = (char)12;

        public WindowStage()
        {
            Shelf.AddFont(
                FONT, letter => letter > ' ' || letter == MARK || letter == MARK_POINTED_AT ? (5, 9) : (0, 0));
            Shelf.Add($"graphics/interface/windows/{FRAME}.pcx", 64, 64);
            Shelf.Add("graphics/mouse_cursor", 32, 32);
            Painter = PaintingUnderTest.Painter(Shelf, new Dice(1));
            Board = PaintingUnderTest.Board(Painter, Pointer, new Clock(), place => Pointer.Place = place);
            Windows = WindowsUnderTest.Windows(Painter, this, Holds, Pointer, Board);
            Windows.Begin(Story, this);
        }

        public PictureShelf Shelf { get; } = new PictureShelf();

        public Holds Holds { get; } = new Holds();

        public Pointer Pointer { get; } = new Pointer { Place = new Vector2(-50f, -50f) };

        public Story Story { get; } = new Story { Played = 100_000 };

        public IPainter Painter { get; }

        public IDialogWindows Windows { get; }

        /// <summary>The open windows.</summary>
        public List<WindowPage> Open { get; } = new List<WindowPage>();

        public List<string> Asked { get; } = new List<string>();

        public bool HasSubtitles { get; set; }

        /// <summary>The controls over the windows, of which there are none at first.</summary>
        public IControlBoard Board { get; }

        int IDialogsRun.PointedAt { get; set; }

        int IDialogsRun.WindowInTurn => 0;

        /// <summary>
        /// A window without a frame that has been open for long, so that its text is all there. It is put to the open
        /// ones.
        /// </summary>
        public WindowPage Add(int number, string body = "", params string[] choices)
        {
            var offered = new PageChoice[choices.Length];
            for (int index = 0; index < choices.Length; index++)
            {
                offered[index] = new PageChoice(index, choices[index]);
            }

            var page = new WindowPage
            {
                Window = number, Font = FONT, Style = "NULL", Body = body, Choices = offered,
                HasChoices = offered.Length > 0,
            };
            Open.Add(page);
            return page;
        }

        /// <summary>One frame, after so many milliseconds.</summary>
        public Painted Frame(int milliseconds = 20)
        {
            Story.Played += milliseconds;
            Windows.Frame();
            var painted = new Painted(Shelf);
            Windows.Paint(painted.Cutouts);
            return painted;
        }

        /// <summary>Moves the pointer. It takes a frame until that is seen.</summary>
        public Painted Point(float x, float y)
        {
            Pointer.Place = new Vector2(x, y);
            return Frame();
        }

        /// <summary>Points and clicks: a frame with the button down and one with it up.</summary>
        public Painted Click(float x, float y)
        {
            Pointer.Buttons = 1;
            Point(x, y);
            Pointer.Buttons = 0;
            return Frame();
        }

        IReadOnlyList<WindowPage> IDialogsRun.Pages() => Open.ToArray();

        void IDialogsRun.Choose(int window, int choice) => Asked.Add($"choose {window} {choice}");

        void IDialogsRun.GoOn(int window) => Asked.Add($"go on {window}");

        void IDialogsRun.Close(int window) => Asked.Add($"close {window}");

        void IDialogsRun.CloseAll() => throw new NotSupportedException();

        void IDialogsRun.SetUp() => throw new NotSupportedException();

        void IDialogsRun.Leave() => throw new NotSupportedException();

        void IDialogsRun.Read(string name) => throw new NotSupportedException();

        void IDialogsRun.Enter(string mapName) => throw new NotSupportedException();

        void IDialogsRun.Continue(string mapName) => throw new NotSupportedException();

        bool IDialogsRun.Run(string entry) => throw new NotSupportedException();

        void IDialogsRun.Frame() => throw new NotSupportedException();

        double IDialogsRun.Number(string name) => throw new NotSupportedException();

        void IDialogsRun.Set(string name, double number) => throw new NotSupportedException();

        string IDialogsRun.Text(string name) => throw new NotSupportedException();

        void IDialogsRun.Set(string name, string text) => throw new NotSupportedException();

        float ISettings.Number(string name) => name == "subtitles" && HasSubtitles ? 1f : 0f;

        string ISettings.Text(string name) => name == "subtitles" && HasSubtitles ? "1" : "0";

        int ISettings.Changes => 0;

        string ISettings.User => null;

        void ISettings.Add(string name, string start) => throw new NotSupportedException();

        void ISettings.Set(string name, string value) => throw new NotSupportedException();

        void ISettings.Set(string name, float value) => throw new NotSupportedException();

        float ISettings.Start(string setting) => throw new NotSupportedException();

        bool ISettings.TryRange(string setting, out float lowest, out float highest) =>
            throw new NotSupportedException();

        void ISettings.Apply(SettingsFor use) => throw new NotSupportedException();

        IReadOnlyList<string> ISettings.Users() => throw new NotSupportedException();

        bool ISettings.IsUserName(string name) => throw new NotSupportedException();

        void ISettings.Load(string user) => throw new NotSupportedException();

        void ISettings.Save() => throw new NotSupportedException();
    }
}
