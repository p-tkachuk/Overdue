using System;
using System.Collections.Generic;
using System.Numerics;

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

        public int X { get; set; }

        public int Y { get; set; }

        public int Width { get; set; } = 100;

        public int Height { get; set; } = 50;

        public string Font { get; set; } = USUAL_FONT;

        /// <summary>It is not there for the player: not painted, not pointed at, and it has no keys.</summary>
        public bool IsHidden { get; set; }

        /// <summary>Nothing of it is painted. The player can work it all the same.</summary>
        public bool IsUnseen { get; set; }

        /// <summary>
        /// The pointer passes it by, and what is written on a button or in a list is faint. If it has the keys it
        /// keeps them.
        /// </summary>
        public bool IsDim { get; set; }

        /// <summary>Nobody can give it the keys. A click on it takes them from whoever has them all the same.</summary>
        public bool NeverHasKeys { get; set; }

        /// <summary>
        /// What a line of help says while the player points at it; null for nothing. Read by the screen that has such a
        /// line, never by the board.
        /// </summary>
        public string Help { get; set; }

        /// <summary>Where Tab and the arrow keys lead from it; null for nowhere.</summary>
        public Ways Ways { get; set; }
    }

    /// <summary>A button.</summary>
    public sealed class PushButton : Control
    {
        public PushButton(int x, int y)
            : base(x, y)
        {
        }

        /// <summary>What is written on it; empty for nothing.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Whether its text is broken into lines that fit it. Else it is one line.</summary>
        public bool IsWrapped { get; set; }

        /// <summary>The colour of its text; null for the colours of the font.</summary>
        public Vector4? TextColor { get; set; }

        /// <summary>Whether its picture or box is painted. Without it only the text is.</summary>
        public bool HasBack { get; set; } = true;

        /// <summary>The path of its picture; null for none, and then it is a box of two colours.</summary>
        public string Picture { get; set; }

        /// <summary>
        /// The picture while the player points at it, and while it has the keys. Null for the usual one.
        /// </summary>
        public string BrightPicture { get; set; }

        /// <summary>The picture right after a click. Null for the usual one.</summary>
        public string PressedPicture { get; set; }

        /// <summary>The picture while it is dim. Null for the usual one.</summary>
        public string DimPicture { get; set; }

        /// <summary>Whether its pictures are stretched to its size. Else they have their own.</summary>
        public bool IsStretched { get; set; }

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

        /// <summary>
        /// Whether the lines after a bullet, "@" or "|", stand under its text. It counts when a text is written.
        /// </summary>
        public bool HasHangingLines { get; set; }

        /// <summary>How much of its width a line has to leave free. It counts when a text is written.</summary>
        public int Margin { get; set; } = 30;

        /// <summary>The colour of its text; null for the colours of the font.</summary>
        public Vector4? TextColor { get; set; }

        /// <summary>Whether its bar has a slider. Else it has only the two arrows.</summary>
        public bool HasSlider { get; set; } = true;

        /// <summary>
        /// All its lines. <see cref="IControlBoard.Write"/> adds to them. One that begins with "//-" is a rule.
        /// </summary>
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
