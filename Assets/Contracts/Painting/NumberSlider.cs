using System;

namespace Overdue.Painting
{
    /// <summary>
    /// A bar in whose place the player sets a number between 0 and the most of the bar: with the pointer, the arrow
    /// keys, plus, minus and digits. The bar is in the middle of the control.
    /// </summary>
    public sealed class NumberSlider : Control
    {
        public NumberSlider(int x, int y)
            : base(x, y)
        {
            Width = 100;
            Height = 24;
        }

        /// <summary>
        /// What it looks like, and its number: <see cref="FigureBar.Value"/>, always a whole one after the player has
        /// set it. The board sees to <see cref="FigureBar.IsLit"/>, which says whether it has the keys, and has
        /// <see cref="FigureBar.Before"/> go along with the number.
        /// </summary>
        public FigureBar Bar { get; } = new FigureBar { Most = 100f, IsTitleAbove = true, TitleFont = "_anox6" };

        /// <summary>
        /// Whether digits that are typed one after the other make a number. With Control a digit is a tenth of the most
        /// in any case.
        /// </summary>
        public bool TakesDigits { get; set; }

        /// <summary>Asked each time when the player has set another number, also while he drags.</summary>
        public Action Changed { get; set; }

        /// <summary>
        /// Asked when the player lets go of it, and after each key that it goes by, whether or not the number is
        /// another.
        /// </summary>
        public Action Settled { get; set; }
    }
}
