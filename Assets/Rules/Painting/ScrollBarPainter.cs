using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Painting
{
    /// <summary>Paints scroll bars.</summary>
    internal sealed class ScrollBarPainter
    {
        private const string PICTURES = "graphics/interface/generic/";

        // The part of a frame's picture that is a piece of its left side.
        private const int SIDE_TOP = 16;
        private const int SIDE_SIZE = 16;

        private static readonly EdgedBox TRACK =
            new EdgedBox(ControlColors.Of(0, 240, 255, 255), ControlColors.Of(0, 48, 63, 255));

        // It has no frame: its track is a box.
        private readonly BarLook usual = new BarLook
        {
            Slider = PICTURES + "slider.tga",
            SliderLit = PICTURES + "sliderb.tga",
            UpperArrow = PICTURES + "upbtn.tga",
            UpperArrowLit = PICTURES + "upbtnb.tga",
            UpperArrowPressed = PICTURES + "upbtnp.tga",
            LowerArrow = PICTURES + "downbtn.tga",
            LowerArrowLit = PICTURES + "downbtnb.tga",
            LowerArrowPressed = PICTURES + "downbtnp.tga",
        };

        private readonly IPainter painter;

        public ScrollBarPainter(IPainter painter)
        {
            this.painter = painter;
        }

        /// <summary>Paints the bar of a control, if it has one.</summary>
        /// <param name="look">Null for the usual one.</param>
        /// <param name="frame">The picture of the control's own frame; null for none.</param>
        public void Paint(
            List<Cutout> to, in ScrolledRows rows, in ControlUse use, BarLook look, string frame = null)
        {
            if (!rows.HasBar)
            {
                return;
            }

            var bar = new ScrollBar(rows);
            if (look == null)
            {
                TRACK.Paint(to, bar.Left, bar.TrackTop, ScrollBar.WIDTH, bar.TrackEnd - bar.TrackTop);
            }
            else
            {
                PaintSide(to, string.IsNullOrEmpty(frame) ? look.Frame : frame, bar);
            }

            PaintParts(to, bar, use, look ?? usual, use.Held?.Slider ?? bar.SliderAt(rows.Top));
        }

        private void PaintSide(List<Cutout> to, string frame, in ScrollBar bar)
        {
            if (string.IsNullOrEmpty(frame))
            {
                return;
            }

            for (int top = bar.UpperArrow; top < bar.TrackEnd; top += SIDE_SIZE)
            {
                painter.Part(
                    to, frame, new Vector2(bar.Left - SIDE_SIZE, top), new Vector2(0f, SIDE_TOP),
                    new Vector2(SIDE_SIZE, Math.Min(SIDE_SIZE, bar.TrackEnd - top)));
            }
        }

        private void PaintParts(List<Cutout> to, in ScrollBar bar, in ControlUse use, BarLook look, int slider)
        {
            BarPart pointedAt = use.Pixel is Vector2 pixel ? bar.PartAt(pixel, slider) : BarPart.None;
            BarPart clicked = use.Held?.Clicked ?? BarPart.None;
            if (bar.HasSlider)
            {
                bool isLit = pointedAt == BarPart.Slider || clicked == BarPart.Slider;
                Paint(to, isLit ? look.SliderLit : look.Slider, bar.Left, slider);
            }

            string upper = PictureOf(
                BarPart.UpperArrow, pointedAt, clicked, look.UpperArrow, look.UpperArrowLit, look.UpperArrowPressed);
            Paint(to, upper, bar.Left, bar.UpperArrow);
            string lower = PictureOf(
                BarPart.LowerArrow, pointedAt, clicked, look.LowerArrow, look.LowerArrowLit, look.LowerArrowPressed);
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

        private void Paint(List<Cutout> to, string picture, int x, int y)
        {
            if (!string.IsNullOrEmpty(picture))
            {
                painter.Picture(to, picture, new Vector2(x, y), null, Vector4.One);
            }
        }
    }
}
