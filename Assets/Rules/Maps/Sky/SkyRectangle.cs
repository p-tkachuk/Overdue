using System;

namespace Overdue.Maps
{
    /// <summary>
    /// A rectangle on a side of the sky's box, by how far it reaches from the side's middle: 1 is the side's edge.
    /// </summary>
    internal struct SkyRectangle
    {
        // Less than this, a hundredth of a pixel on any screen, is nothing: a window that only touches the side.
        private const double NARROWEST = 1e-6;

        /// <summary>One that holds nothing yet.</summary>
        public static SkyRectangle Nothing => new SkyRectangle
        {
            Left = double.MaxValue, Bottom = double.MaxValue, Right = double.MinValue, Top = double.MinValue,
        };

        /// <summary>The whole side.</summary>
        public static SkyRectangle Whole => new SkyRectangle { Left = -1, Bottom = -1, Right = 1, Top = 1 };

        public double Left { get; private set; }

        public double Right { get; private set; }

        public double Bottom { get; private set; }

        public double Top { get; private set; }

        /// <summary>Whether it holds the whole side, so that nothing makes it larger.</summary>
        public bool IsWhole => Left <= -1 && Bottom <= -1 && Right >= 1 && Top >= 1;

        public bool IsNothing => !(Right - Left > NARROWEST && Top - Bottom > NARROWEST);

        /// <summary>Makes it as large as it has to be to hold a point too.</summary>
        public void Include(double right, double top)
        {
            Left = Math.Min(Left, right);
            Right = Math.Max(Right, right);
            Bottom = Math.Min(Bottom, top);
            Top = Math.Max(Top, top);
        }

        /// <summary>Makes it as large as it has to be to hold another one too, which is not nothing.</summary>
        public void Include(SkyRectangle other)
        {
            Include(other.Left, other.Bottom);
            Include(other.Right, other.Top);
        }
    }
}
