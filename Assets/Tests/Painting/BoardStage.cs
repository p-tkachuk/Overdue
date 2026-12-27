using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A board with made-up fonts and pictures. The letters of the font "plain" are 5 wide and 9 high, so each goes 6
    /// on. Those of the font that a control has by itself are 7 wide and 9 high.
    /// </summary>
    internal sealed class BoardStage
    {
        public const string FONT = "plain";

        public BoardStage()
        {
            Shelf.AddFont(FONT, 5, 9);
            Shelf.AddFont(Control.USUAL_FONT, 7, 9);
            foreach (string name in new[] { "up", "bright", "pressed" })
            {
                Shelf.Add($"game/{name}.tga", 24, 12);
            }

            foreach (string name in new[]
            {
                "slider", "sliderb", "upbtn", "upbtnb", "upbtnp", "downbtn", "downbtnb", "downbtnp",
            })
            {
                Shelf.Add($"graphics/interface/generic/{name}.tga", 16, 16);
            }

            Painter = PaintingUnderTest.Painter(Shelf, new Dice(1));
            Board = PaintingUnderTest.Board(Painter, Pointer, Clock);
        }

        public PictureShelf Shelf { get; } = new PictureShelf();

        public Pointer Pointer { get; } = new Pointer { Place = new Vector2(-50f, -50f) };

        public Clock Clock { get; } = new Clock();

        public IPainter Painter { get; }

        public IControlBoard Board { get; }

        /// <summary>What the buttons called, such as "a clicked" and "a released".</summary>
        public List<string> Called { get; } = new List<string>();

        /// <summary>Puts a button on the board that notes its calls.</summary>
        public PushButton Button(string name, int x, int y, int width, int height)
        {
            var button = new PushButton(x, y) { Width = width, Height = height, Font = FONT };
            button.Clicked = () => Called.Add($"{name} clicked");
            button.Released = () => Called.Add($"{name} released");
            Board.Add(button);
            return button;
        }

        /// <summary>
        /// Puts a box on the board with its left upper corner at 100, 50, 80 wide, and so many lines "0", "1" and so
        /// on in it. It shows five of them, 12 apart, so it is 60 high.
        /// </summary>
        public TextBox Box(int lines)
        {
            var box = new TextBox(100, 50) { Width = 80, Height = 60, LineHeight = 12, Font = FONT, HasFrame = false };
            Board.Add(box);
            for (int line = 0; line < lines; line++)
            {
                Board.Write(box, line.ToString());
            }

            return box;
        }

        /// <summary>One frame, with the pointer and the button as they were.</summary>
        public Painted Frame(int milliseconds = 20)
        {
            Clock.Advance(milliseconds / 1000f, false, false);
            Board.Frame(true);
            return Paint();
        }

        public Painted Paint()
        {
            var painted = new Painted(Shelf);
            Board.Paint(painted.Cutouts);
            return painted;
        }

        public Painted Point(float x, float y)
        {
            Pointer.Place = new Vector2(x, y);
            return Frame();
        }

        /// <summary>The button goes down at a place.</summary>
        public Painted Down(float x, float y)
        {
            Pointer.Buttons = 1;
            return Point(x, y);
        }

        /// <summary>The button goes up where the pointer is.</summary>
        public Painted Up()
        {
            Pointer.Buttons = 0;
            return Frame();
        }

        public void Click(float x, float y)
        {
            Down(x, y);
            Up();
        }

        /// <summary>What the buttons called since this was asked last.</summary>
        public string Taken()
        {
            string all = string.Join(", ", Called);
            Called.Clear();
            return all;
        }
    }
}
