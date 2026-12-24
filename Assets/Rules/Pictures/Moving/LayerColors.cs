using System;
using System.IO;
using System.Runtime.InteropServices;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>The colours of two layers: the top row of a picture that is as wide as there are bytes.</summary>
    internal sealed class LayerColors
    {
        private const int COUNT = 256;

        /// <exception cref="InvalidDataException">The picture has another width, or no colours of its own.</exception>
        public LayerColors(StillPicture picture)
        {
            FormatGuard.Require(
                picture.Picture.Width == COUNT
                    && (picture.Channels == Channels.Color || picture.Channels == Channels.ColorAlpha),
                "The palette of two layers is not 256 pixels wide, or has no colours.");
            Span<byte> top = picture.Picture.Pixels.AsSpan(0, COUNT * Picture.PIXEL_SIZE);
            Pixels = MemoryMarshal.Cast<byte, uint>(top).ToArray();
            for (int at = Pixel.ALPHA; at < top.Length; at += Picture.PIXEL_SIZE)
            {
                HasAlpha |= top[at] < byte.MaxValue;
            }
        }

        /// <summary>The four bytes of a pixel for each number, as they lie in the memory.</summary>
        public uint[] Pixels { get; }

        /// <summary>Whether one of them can be seen through.</summary>
        public bool HasAlpha { get; }

        /// <summary>How many bytes they take up.</summary>
        public int Size => Pixels.Length * sizeof(uint);
    }
}
