using System.Numerics;

namespace Overdue.Painting
{
    /// <summary>
    /// The scroll bar of a control from a click on it until the button of the mouse goes up. A slider follows the
    /// pointer meanwhile.
    /// </summary>
    internal sealed class HeldBar
    {
        private readonly int topAtClick;
        private Vector2 pointer;

        // How far below the top of the slider the pointer has it.
        private int grip;

        /// <summary>Scrolls by what was clicked on.</summary>
        /// <param name="rows">Those of a control that has a scroll bar.</param>
        /// <param name="pixel">Where the pointer is.</param>
        public HeldBar(in ScrolledRows rows, Vector2 pixel)
        {
            Control = rows.Control;
            pointer = pixel;
            topAtClick = rows.Top;
            var bar = new ScrollBar(rows);
            Clicked = bar.PartAt(pixel, bar.SliderAt(rows.Top));
            switch (Clicked)
            {
                case BarPart.UpperArrow:
                    rows.Scroll(-1);
                    break;
                case BarPart.LowerArrow:
                    rows.Scroll(1);
                    break;
                case BarPart.AboveSlider:
                    rows.Scroll(-rows.Page);
                    break;
                case BarPart.BelowSlider:
                    rows.Scroll(rows.Page);
                    break;
                case BarPart.Slider:
                    Grasp(bar, rows.Top);
                    break;
            }
        }

        public Control Control { get; }

        /// <summary>On what the button went down.</summary>
        public BarPart Clicked { get; }

        /// <summary>Where the pointer has the slider; null while it does not, so that it stands by the rows.</summary>
        public int? Slider { get; private set; }

        /// <summary>One frame with the button still down.</summary>
        /// <param name="rows">Those of the same control, as they are now.</param>
        /// <param name="pixel">Where the pointer is now.</param>
        public void Follow(in ScrolledRows rows, Vector2 pixel)
        {
            bool hasMoved = pixel != pointer;
            pointer = pixel;
            if (Clicked != BarPart.Slider || !rows.HasBar || !rows.HasSlider)
            {
                return;
            }

            var bar = new ScrollBar(rows);
            if (Slider == null)
            {
                if (bar.PartAt(pointer, bar.SliderAt(rows.Top)) == BarPart.Slider)
                {
                    Grasp(bar, rows.Top);
                }
                else if (hasMoved && bar.IsFar(pointer))
                {
                    rows.ScrollTo(topAtClick);
                }
            }
            else if (hasMoved)
            {
                Drag(bar, rows);
            }
        }

        private void Grasp(in ScrollBar bar, int top)
        {
            int slider = bar.SliderAt(top);
            grip = (int)pointer.Y - slider;
            Slider = slider;
        }

        private void Drag(in ScrollBar bar, in ScrolledRows rows)
        {
            int slider = bar.NearestSlider((int)pointer.Y - grip);
            rows.ScrollTo(bar.IsFar(pointer) ? topAtClick : bar.RowAt(slider) ?? rows.Top);

            // The pointer loses it as soon as it is on anything else.
            Slider = bar.PartAt(pointer, slider) == BarPart.Slider ? slider : (int?)null;
        }
    }
}
