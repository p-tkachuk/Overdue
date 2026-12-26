using System;
using System.Numerics;
using Overdue.Painting;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Where everything of the scroll bar of a box stands: an arrow at its top and one at its end, and between them the
    /// slider. The slider can be where the pointer has it, so its place is handed in.
    /// </summary>
    internal readonly struct ScrollBar
    {
        /// <summary>How wide it is.</summary>
        public const int WIDTH = 16;

        // The pointer is on it from its left side to so much further.
        private const int LAST_PIXEL = 14;

        // From the top of the box to where the way of the slider and the track begin.
        private const int ABOVE_TRACK = 14;

        // From the end of the box up to the lower arrow, and to the lowest place of the slider.
        private const int LOWER_ARROW = 17;
        private const int LAST_SLIDER = 31;

        private const int SLIDER_HEIGHT = 16;

        // Beyond this the pointer is far away, in pixels from the left side of the bar, and from the box up and down.
        private const int FAR_LEFT = 20;
        private const int FAR_RIGHT = 36;
        private const int FAR_FROM_BOX = 20;

        private readonly int top;
        private readonly int end;

        // How many lines there are beyond those that are shown, and so how far it scrolls.
        private readonly int hidden;

        /// <param name="box">One for which there is a bar.</param>
        public ScrollBar(TextBox box)
        {
            Left = box.X + box.Width - WIDTH;
            top = box.Y;
            end = box.Y + box.ShownHeight();
            hidden = box.LastTop();
        }

        public int Left { get; }

        public int UpperArrow => top;

        public int LowerArrow => end - LOWER_ARROW;

        public int TrackTop => top + ABOVE_TRACK;

        public int TrackEnd => end - 1;

        // How far the slider goes. Below 0 in a box of few lines, where the arrows have no room between them.
        private int Way => end - LAST_SLIDER - TrackTop;

        /// <summary>Whether a box has one: when it has more lines than it shows.</summary>
        public static bool IsThere(TextBox box) => box.Lines.Count > box.Rows;

        /// <summary>Where the slider stands for the uppermost line that is shown.</summary>
        public int SliderAt(int line) => TrackTop + Way * Math.Clamp(line, 0, hidden) / hidden;

        /// <summary>Which line is the uppermost when the slider stands somewhere.</summary>
        /// <returns>Null when it has no way to go, so that its place says nothing.</returns>
        public int? LineAt(int slider) => Way > 0 ? hidden * (slider - TrackTop) / Way : (int?)null;

        /// <summary>The place next to another one where the slider can be.</summary>
        public int NearestSlider(int place) => TrackTop + Math.Clamp(place - TrackTop, 0, Math.Max(0, Way));

        /// <param name="slider">Where the slider stands.</param>
        public BarPart PartAt(Vector2 pixel, int slider)
        {
            if (pixel.X < Left || pixel.X > Left + LAST_PIXEL)
            {
                return BarPart.None;
            }

            if (pixel.Y < TrackTop)
            {
                return BarPart.UpperArrow;
            }

            if (pixel.Y > LowerArrow)
            {
                return BarPart.LowerArrow;
            }

            if (pixel.Y < slider)
            {
                return BarPart.AboveSlider;
            }

            return pixel.Y > slider + SLIDER_HEIGHT ? BarPart.BelowSlider : BarPart.Slider;
        }

        /// <summary>Whether the pointer is so far away that a slider that it holds goes back.</summary>
        public bool IsFar(Vector2 pixel) => pixel.X < Left - FAR_LEFT || pixel.X > Left + FAR_RIGHT
            || pixel.Y < top - FAR_FROM_BOX || pixel.Y > end + FAR_FROM_BOX;
    }
}
