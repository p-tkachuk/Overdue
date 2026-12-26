using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Paints boxes of text and their scroll bars.</summary>
    internal sealed class BoxPainter
    {
        // How far the lines stand from the left side.
        private const int BEFORE_LINES = 2;

        private const string PICTURES = "graphics/interface/generic/";
        private const string SLIDER = PICTURES + "slider.tga";
        private const string SLIDER_LIT = PICTURES + "sliderb.tga";
        private const string UPPER = PICTURES + "upbtn.tga";
        private const string UPPER_LIT = PICTURES + "upbtnb.tga";
        private const string UPPER_PRESSED = PICTURES + "upbtnp.tga";
        private const string LOWER = PICTURES + "downbtn.tga";
        private const string LOWER_LIT = PICTURES + "downbtnb.tga";
        private const string LOWER_PRESSED = PICTURES + "downbtnp.tga";

        private static readonly EdgedBox TRACK =
            new EdgedBox(ControlColors.Of(0, 240, 255, 255), ControlColors.Of(0, 48, 63, 255));

        private readonly IPainter painter;

        public BoxPainter(IPainter painter)
        {
            this.painter = painter;
        }

        /// <param name="held">Its scroll bar while the button of the mouse is held on it; null when it is not.</param>
        /// <param name="pixel">Where the pointer is on the box; null when it does not point at it.</param>
        public void Paint(List<Cutout> to, TextBox box, HeldBar held, Vector2? pixel)
        {
            if (box.HasFrame)
            {
                ControlFrame.Paint(to, box, box.ShownHeight());
            }

            if (painter.Font(box.Font) is IFont font)
            {
                PaintLines(to, box, font);
            }

            if (ScrollBar.IsThere(box))
            {
                PaintBar(to, new ScrollBar(box), box, held, pixel);
            }
        }

        private static void PaintLines(List<Cutout> to, TextBox box, IFont font)
        {
            int above = (box.LineHeight - font.Height) / 2;
            for (int row = 0; row < box.Rows; row++)
            {
                int line = box.Top + row;
                if (line >= 0 && line < box.Lines.Count)
                {
                    font.Line(
                        to, box.Lines[line], box.X + BEFORE_LINES, box.Y + row * box.LineHeight + above,
                        ControlColors.PLAIN);
                }
            }
        }

        private void PaintBar(List<Cutout> to, in ScrollBar bar, TextBox box, HeldBar held, Vector2? pixel)
        {
            int slider = held?.Slider ?? bar.SliderAt(box.Top);
            BarPart pointedAt = pixel is Vector2 place ? bar.PartAt(place, slider) : BarPart.None;
            BarPart clicked = held?.Clicked ?? BarPart.None;
            TRACK.Paint(to, bar.Left, bar.TrackTop, ScrollBar.WIDTH, bar.TrackEnd - bar.TrackTop);

            bool isLit = pointedAt == BarPart.Slider || clicked == BarPart.Slider;
            Paint(to, isLit ? SLIDER_LIT : SLIDER, bar.Left, slider);
            string upper = PictureOf(BarPart.UpperArrow, pointedAt, clicked, UPPER, UPPER_LIT, UPPER_PRESSED);
            Paint(to, upper, bar.Left, bar.UpperArrow);
            string lower = PictureOf(BarPart.LowerArrow, pointedAt, clicked, LOWER, LOWER_LIT, LOWER_PRESSED);
            Paint(to, lower, bar.Left, bar.LowerArrow);
        }

        // An arrow is only pressed while the pointer is on it, and lit when the button went down elsewhere.
        private static string PictureOf(
            BarPart arrow, BarPart pointedAt, BarPart clicked, string usual, string lit, string pressed)
        {
            if (pointedAt != arrow)
            {
                return usual;
            }

            return clicked == arrow ? pressed : lit;
        }

        private void Paint(List<Cutout> to, string picture, int x, int y) =>
            painter.Picture(to, picture, new Vector2(x, y), null, Vector4.One);
    }
}
