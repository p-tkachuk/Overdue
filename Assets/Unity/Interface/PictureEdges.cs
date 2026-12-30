namespace Overdue.Unity.Interface
{
    /// <summary>
    /// How the pixels of a picture go over into each other when it is seen larger than it is. The numbers are those of
    /// Cutout.shader.
    /// </summary>
    internal enum PictureEdges
    {
        /// <summary>Not at all: each pixel of the window shows one of the picture.</summary>
        Squares = 0,

        /// <summary>Evenly from the middle of one to that of the next.</summary>
        Smooth = 1,

        /// <summary>Only in the one pixel of the window in which they meet.</summary>
        Fine = 2,

        /// <summary>
        /// Each pixel of the window shows the mean of all that lies under it, for a picture that is seen smaller than it
        /// is. Seen larger, it goes over as with <see cref="Smooth"/>.
        /// </summary>
        Mean = 3,
    }
}
