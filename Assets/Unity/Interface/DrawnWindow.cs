namespace Overdue.Unity.Interface
{
    /// <summary>What is drawn into: the picture that fills the window, or whatever the camera has instead.</summary>
    internal readonly struct DrawnWindow
    {
        /// <param name="isTurned">Whether its upper rim is the lower one of the graphics card's clip space.</param>
        public DrawnWindow(int width, int height, bool isTurned)
        {
            Width = width;
            Height = height;
            IsTurned = isTurned;
        }

        /// <summary>In pixels, as it is shown in the end: it may be drawn in more of them.</summary>
        public int Width { get; }

        public int Height { get; }

        public bool IsTurned { get; }
    }
}
