namespace Overdue.Painting
{
    /// <summary>What of a scroll bar the pointer is on.</summary>
    internal enum BarPart
    {
        /// <summary>It is beside the bar.</summary>
        None,

        UpperArrow,

        LowerArrow,

        /// <summary>What is between the upper arrow and the slider.</summary>
        AboveSlider,

        Slider,

        BelowSlider,
    }
}
