using System;
using System.Buffers.Binary;
using System.IO;
using Overdue.Basics;

namespace Overdue.Pictures
{
    /// <summary>The size of a JPG and its three colours.</summary>
    internal sealed class JpgFrame
    {
        public const int COLORS = 3;

        // Where its content has what, and how long the entry of a colour is.
        private const int BITS_AT = 0;
        private const int HEIGHT_AT = 1;
        private const int WIDTH_AT = 3;
        private const int COUNT_AT = 5;
        private const int COLORS_AT = 6;
        private const int COLOR_SIZE = 3;

        private const int BITS = 8;

        // How many blocks of a colour are in a unit: those beside each other in the upper half, those below each other
        // in the lower one.
        private const int ACROSS_SHIFT = 4;
        private const int DOWN_MASK = 0x0F;
        private const int MOST_BLOCKS = 4;

        /// <exception cref="InvalidDataException">The picture is none of the game's kind.</exception>
        public JpgFrame(ReadOnlySpan<byte> content, bool isProgressive, int fileLength)
        {
            FormatGuard.Require(
                content.Length >= COLORS_AT + COLORS * COLOR_SIZE && content[BITS_AT] == BITS
                    && content[COUNT_AT] == COLORS,
                "A JPG has other than three colours of 8 bits.");
            IsProgressive = isProgressive;
            Width = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(WIDTH_AT));
            Height = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(HEIGHT_AT));
            PictureSize.Require(Width, Height);

            // Each block takes one bit at least.
            PictureSize.RequireEnough(
                fileLength, BITS, COLORS * Parts(Width, JpgBlock.SIDE) * Parts(Height, JpgBlock.SIDE));

            int shape = content[COLORS_AT + 1];
            BlocksAcross = shape >> ACROSS_SHIFT;
            BlocksDown = shape & DOWN_MASK;
            FormatGuard.Require(
                BlocksAcross > 0 && BlocksAcross <= MOST_BLOCKS && BlocksDown > 0 && BlocksDown <= MOST_BLOCKS,
                "A JPG has units of an impossible shape.");
            UnitsWide = Parts(Width, BlocksAcross * JpgBlock.SIDE);
            UnitsHigh = Parts(Height, BlocksDown * JpgBlock.SIDE);
            Components = new JpgComponent[COLORS];
            for (int color = 0; color < COLORS; color++)
            {
                ReadOnlySpan<byte> entry = content.Slice(COLORS_AT + color * COLOR_SIZE, COLOR_SIZE);
                FormatGuard.Require(entry[1] == shape, "The colours of a JPG have different resolutions.");
                Components[color] =
                    new JpgComponent(entry[0], entry[2], UnitsWide * BlocksAcross, UnitsHigh * BlocksDown);
            }
        }

        public bool IsProgressive { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Blocks beside each other in a unit. A scan with several colours goes unit by unit.</summary>
        public int BlocksAcross { get; }

        /// <summary>Blocks below each other in a unit.</summary>
        public int BlocksDown { get; }

        public int UnitsWide { get; }

        public int UnitsHigh { get; }

        public JpgComponent[] Components { get; }

        /// <summary>How many parts of a size it takes to cover a length.</summary>
        public static int Parts(int length, int size) => (length + size - 1) / size;
    }
}
