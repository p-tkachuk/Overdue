using System;
using Overdue.Pictures;

namespace Overdue.Play
{
    /// <summary>A picture of the level that somebody has asked for.</summary>
    internal readonly struct WantedPicture
    {
        public WantedPicture(int width, int height, Action<Picture> taken)
        {
            Width = width;
            Height = height;
            Taken = taken;
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Gets the picture.</summary>
        public Action<Picture> Taken { get; }
    }
}
