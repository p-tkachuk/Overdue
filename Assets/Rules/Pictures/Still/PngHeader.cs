using System;
using System.Buffers.Binary;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>What a PNG file says about its picture.</summary>
    internal sealed class PngHeader
    {
        // Where the header has what.
        private const int SIZE = 13;
        private const int HEIGHT_AT = 4;
        private const int BITS_AT = 8;
        private const int KIND_AT = 9;
        private const int PACKING_AT = 10;
        private const int FILTERS_AT = 11;
        private const int INTERLACING_AT = 12;

        private const int BITS = 8;

        private const int GREY = 0;
        private const int COLOR = 2;
        private const int PALETTE = 3;
        private const int GREY_ALPHA = 4;
        private const int COLOR_ALPHA = 6;

        /// <exception cref="InvalidDataException">The picture is none of the game's kinds.</exception>
        public PngHeader(ReadOnlySpan<byte> content)
        {
            FormatGuard.Require(content.Length >= SIZE, "The header of a PNG is too short.");
            FormatGuard.Require(
                content[BITS_AT] == BITS && content[PACKING_AT] == 0 && content[FILTERS_AT] == 0
                    && content[INTERLACING_AT] == 0,
                "A PNG is interlaced, or has other than 8 bits a channel.");
            Width = BinaryPrimitives.ReadInt32BigEndian(content);
            Height = BinaryPrimitives.ReadInt32BigEndian(content.Slice(HEIGHT_AT));
            PictureSize.Require(Width, Height);
            Channels = content[KIND_AT] switch
            {
                GREY => Channels.Grey,
                COLOR => Channels.Color,
                PALETTE => Channels.Palette,
                GREY_ALPHA => Channels.GreyAlpha,
                COLOR_ALPHA => Channels.ColorAlpha,
                _ => throw new InvalidDataException("A PNG has unknown channels."),
            };
        }

        public int Width { get; }

        public int Height { get; }

        public Channels Channels { get; }

        /// <summary>Bytes for each pixel in the file.</summary>
        public int PixelSize => Channels == Channels.Palette ? 1 : (int)Channels;
    }
}
