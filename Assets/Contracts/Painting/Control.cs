using System;
using System.Collections.Generic;

namespace Overdue.Painting
{
    /// <summary>
    /// Something on the screen of 640 by 480 that the player works with the pointer and a few keys. Whoever shows it
    /// makes it, changes it as he likes and keeps it as long as he needs it; <see cref="IControlBoard"/> paints and
    /// works those that were put on it.
    /// </summary>
    public abstract class Control
    {
        /// <summary>The font that a control has as long as nobody gives it another.</summary>
        public const string USUAL_FONT = "standardbg2";

        /// <param name="x">Its left side.</param>
        /// <param name="y">Its top.</param>
        protected Control(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public int Width { get; set; } = 100;

        public int Height { get; set; } = 50;

        public string Font { get; set; } = USUAL_FONT;

        /// <summary>Nothing of it is painted. The player can work it all the same.</summary>
        public bool IsUnseen { get; set; }

        /// <summary>
        /// The pointer passes it by, and a button is painted faintly. If it has the keys it keeps them.
        /// </summary>
        public bool IsDim { get; set; }

        /// <summary>Nobody can give it the keys. A click on it takes them from whoever has them all the same.</summary>
        public bool NeverHasKeys { get; set; }
    }

    /// <summary>A button.</summary>
    public sealed class PushButton : Control
    {
        public PushButton(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>What is written on it, in one line; empty for nothing.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>The path of its picture; null for none, and then it is a box of two colours.</summary>
        public string Picture { get; set; }

        /// <summary>
        /// The picture while the player points at it, and while it has the keys. Null for the usual one.
        /// </summary>
        public string BrightPicture { get; set; }

        /// <summary>The picture right after a click. Null for the usual one.</summary>
        public string PressedPicture { get; set; }

        /// <summary>Asked when the mouse button goes down on it, or the player presses it with a key.</summary>
        public Action Clicked { get; set; }

        /// <summary>Asked when the mouse button goes up while the pointer is on it.</summary>
        public Action Released { get; set; }
    }

    /// <summary>
    /// A box of lines, with a bar at its right to scroll them when there are more than it has room for.
    /// </summary>
    public sealed class TextBox : Control
    {
        public TextBox(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>How far one line is below the one before.</summary>
        public int LineHeight { get; set; } = 10;

        /// <summary>How many lines it shows at once. It is only as high as these are, whatever its height.</summary>
        public int Rows => LineHeight > 0 ? Height / LineHeight : 0;

        /// <summary>Whether it has a frame and a colour behind its lines.</summary>
        public bool HasFrame { get; set; } = true;

        /// <summary>All its lines. <see cref="IControlBoard.Write"/> adds to them.</summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>The number of the uppermost line that is shown, from 0.</summary>
        public int Top { get; set; }
    }

    /// <summary>A bar that fills up from the left, with its share written on it.</summary>
    public sealed class ProgressBar : Control
    {
        public ProgressBar(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>The share of it that is filled, in hundredths: 0 is empty, 100 is full.</summary>
        public int Percent { get; set; }
    }
}
