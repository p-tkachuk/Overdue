using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Holding;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The screen of a shop with everything around it made up. The party has 500, the shop's lines are those that a
    /// test puts into <see cref="Counter"/> before <see cref="Open"/>, and the pointer is where there is nothing.
    /// </summary>
    internal sealed class ShopStage
    {
        private const int FIRST_ROW = 110, ROW_HEIGHT = 22, ROWS = 10;
        private const string NAME_FONT = "anoxthin ";

        public ShopStage()
        {
            Board = new ShopBoard(Pointer, Painter);
            Story.Party.Money = 500;
            Counter = new ShopCounter(Story.Party);
            Screen = new ShopScreen(
                Door, Board, Painter, Painter, Tastes, new ShopRecords(), new ShopTexts(), Machine, Holds, Clock,
                Pointer);
            Screen.Begin(Story);
            Point(0, 0);
        }

        public IScreen Screen { get; }

        public Story Story { get; } = new Story();

        public ShopCounter Counter { get; }

        public ShopDoor Door { get; } = new ShopDoor();

        public ShopBoard Board { get; }

        public ShopPainter Painter { get; } = new ShopPainter();

        public ShopTastes Tastes { get; } = new ShopTastes();

        public ShopSpeaker Machine { get; } = new ShopSpeaker();

        public Holds Holds { get; } = new Holds();

        public Clock Clock { get; } = new Clock();

        public Pointer Pointer { get; } = new Pointer();

        /// <summary>The sounds since the last time, in one line: "done, backdoor".</summary>
        public string Heard
        {
            get
            {
                string all = string.Join(", ", Machine.Heard);
                Machine.Heard.Clear();
                return all;
            }
        }

        /// <summary>
        /// The number of the first line shown and that of the selected one, as painted: "4, 6". "4, -" when none is
        /// marked.
        /// </summary>
        public string Shown
        {
            get
            {
                string[] painted = Paint();
                string first = painted.First(one => one.StartsWith(NAME_FONT, StringComparison.Ordinal));
                int marked = Enumerable.Range(0, ROWS + 1).First(row => row == ROWS || painted.Contains(
                    $"fill 60,{FIRST_ROW + ROW_HEIGHT * row} to 310,{FIRST_ROW + ROW_HEIGHT * row + 16}: 0 240 255"));
                int top = int.Parse(first.Split(' ')[2].Trim('L', ':'));
                return marked == ROWS ? $"{top}, -" : $"{top}, {top + marked}";
            }
        }

        /// <summary>What the line of help says; empty for nothing.</summary>
        public string Help => Paint().Last(one => one.StartsWith("_anox10 ", StringComparison.Ordinal))
            .Replace("_anox10 6,464 ", string.Empty).Replace(": 255 255 0", string.Empty);

        /// <summary>A dialog opens the shop, and it has slid in.</summary>
        /// <returns>The stage itself.</returns>
        public ShopStage Open()
        {
            Door.Shop = Counter;
            Frame(0f);
            Frame(1f);
            Machine.Heard.Clear();
            return this;
        }

        /// <summary>The same, and the player goes to the other side.</summary>
        /// <returns>The stage itself.</returns>
        public ShopStage OpenSelling()
        {
            Open();
            Click(520, 340);
            Frame(1f);
            Point(0, 0);
            Frame();
            Machine.Heard.Clear();
            return this;
        }

        public void Frame(float seconds = 0.01f)
        {
            Clock.Advance(seconds, isStill: false, isBattleStill: false);
            Screen.Frame();
        }

        /// <summary>The pointer is somewhere else, from the next frame on.</summary>
        public void Point(int x, int y) => Pointer.Place = new Vector2(x, y);

        /// <summary>
        /// The pointer goes somewhere, and the button of the mouse goes down in the next frame. It goes up in the one
        /// behind it.
        /// </summary>
        /// <param name="isUp">False to leave it down.</param>
        public void Click(int x, int y, bool isUp = true)
        {
            Point(x, y);
            Frame();
            Pointer.Buttons = 1;
            Frame();
            if (isUp)
            {
                Pointer.Buttons = 0;
                Frame();
            }
        }

        /// <summary>A key goes down so many times, with a frame after each.</summary>
        public void Press(string key, HeldKeys held = HeldKeys.None, int times = 1)
        {
            for (int time = 0; time < times; time++)
            {
                Screen.Press(key, held);
                Frame();
            }
        }

        /// <summary>What is painted, from the back to the front, one line for each thing.</summary>
        public string[] Paint()
        {
            Painter.Forget();
            var to = new List<Cutout>();
            Screen.Paint(to);
            return Painter.Read(to);
        }

        /// <summary>Whether the control with that upper left corner can be used.</summary>
        public bool CanUse(int x, int y) => !Board.Corner(x, y).IsDim;
    }
}
