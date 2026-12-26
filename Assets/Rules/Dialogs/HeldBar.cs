using System.Numerics;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// The scroll bar of a box from a click on it until the button of the mouse goes up. A slider follows the pointer
    /// meanwhile.
    /// </summary>
    internal sealed class HeldBar
    {
        private readonly int lineAtClick;
        private Vector2 pointer;

        // How far below the top of the slider the pointer has it.
        private int grip;

        /// <summary>Scrolls by what was clicked on.</summary>
        /// <param name="box">One that has a scroll bar.</param>
        /// <param name="pixel">Where the pointer is.</param>
        public HeldBar(TextBox box, Vector2 pixel)
        {
            Box = box;
            pointer = pixel;
            lineAtClick = box.Top;
            var bar = new ScrollBar(box);
            Clicked = bar.PartAt(pixel, bar.SliderAt(box.Top));
            switch (Clicked)
            {
                case BarPart.UpperArrow:
                    box.Scroll(-1);
                    break;
                case BarPart.LowerArrow:
                    box.Scroll(1);
                    break;
                case BarPart.AboveSlider:
                    box.Scroll(-box.Page());
                    break;
                case BarPart.BelowSlider:
                    box.Scroll(box.Page());
                    break;
                case BarPart.Slider:
                    Grasp(bar);
                    break;
            }
        }

        public TextBox Box { get; }

        /// <summary>On what the button went down.</summary>
        public BarPart Clicked { get; }

        /// <summary>Where the pointer has the slider; null while it does not, so that it stands by the lines.</summary>
        public int? Slider { get; private set; }

        /// <summary>One frame with the button still down.</summary>
        /// <param name="pixel">Where the pointer is now.</param>
        public void Follow(Vector2 pixel)
        {
            bool hasMoved = pixel != pointer;
            pointer = pixel;
            if (Clicked != BarPart.Slider || !ScrollBar.IsThere(Box))
            {
                return;
            }

            var bar = new ScrollBar(Box);
            if (Slider == null)
            {
                if (bar.PartAt(pointer, bar.SliderAt(Box.Top)) == BarPart.Slider)
                {
                    Grasp(bar);
                }
                else if (hasMoved && bar.IsFar(pointer))
                {
                    Box.ScrollTo(lineAtClick);
                }
            }
            else if (hasMoved)
            {
                Drag(bar);
            }
        }

        private void Grasp(in ScrollBar bar)
        {
            int slider = bar.SliderAt(Box.Top);
            grip = (int)pointer.Y - slider;
            Slider = slider;
        }

        private void Drag(in ScrollBar bar)
        {
            int slider = bar.NearestSlider((int)pointer.Y - grip);
            Box.ScrollTo(bar.IsFar(pointer) ? lineAtClick : bar.LineAt(slider) ?? Box.Top);

            // The pointer loses it as soon as it is on anything else.
            Slider = bar.PartAt(pointer, slider) == BarPart.Slider ? slider : (int?)null;
        }
    }
}
