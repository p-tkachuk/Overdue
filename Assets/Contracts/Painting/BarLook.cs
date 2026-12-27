namespace Overdue.Painting
{
    /// <summary>The paths of the pictures of a scroll bar.</summary>
    public sealed class BarLook
    {
        public string Slider { get; set; }

        /// <summary>The slider while the player points at it or holds it.</summary>
        public string SliderLit { get; set; }

        public string UpperArrow { get; set; }

        /// <summary>The arrow while the player points at it.</summary>
        public string UpperArrowLit { get; set; }

        /// <summary>The arrow while he holds the mouse button on it.</summary>
        public string UpperArrowPressed { get; set; }

        public string LowerArrow { get; set; }

        public string LowerArrowLit { get; set; }

        public string LowerArrowPressed { get; set; }

        /// <summary>
        /// The picture of a frame, one of 64 by 64, whose left side stands behind the slider and the arrows. A list
        /// with a frame of its own has that instead.
        /// </summary>
        public string Frame { get; set; }
    }
}
