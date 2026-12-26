using System.Numerics;

namespace Overdue.Showing
{
    /// <summary>
    /// The mouse in this frame. Held by Play, which takes it from App at the start of each frame; read by whoever has
    /// the pointer, and by the view.
    /// </summary>
    public sealed class Pointer
    {
        /// <summary>
        /// Where the pointer is on the screen of 640 by 480: 0 to 639 from the left and 0 to 479 from the top. In a
        /// window of another shape it can lie beyond them.
        /// </summary>
        public Vector2 Place { get; set; }

        /// <summary>
        /// How far the mouse went since the frame before, to the right and down, in its own counts. It goes on where
        /// the pointer cannot, at the edge of the window.
        /// </summary>
        public Vector2 Step { get; set; }

        /// <summary>
        /// The mouse buttons that are down: 1 for the left one, 2 for the right, 4 for the middle, added up.
        /// </summary>
        public int Buttons { get; set; }
    }
}
