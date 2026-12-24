using System;
using System.Runtime.InteropServices;
using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>Two layers that move through each other. Where they lie on each other they choose a colour.</summary>
    internal sealed class Layers : IMovement
    {
        private readonly Layer mother;
        private readonly Layer father;
        private readonly LayerColors colors;
        private readonly int width;
        private readonly int height;

        public Layers(Layer mother, Layer father, LayerColors colors, int width, int height)
        {
            this.mother = mother;
            this.father = father;
            this.colors = colors;
            this.width = width;
            this.height = height;
            First = new byte[width * height * Picture.PIXEL_SIZE];
            Lay(First, 0, 0, 0, 0);
        }

        /// <summary>The pixels as they are when it starts, with both layers in the top left corner.</summary>
        public byte[] First { get; }

        public bool HasAlpha => colors.HasAlpha;

        public bool IsSmooth => true;

        public bool IsRepeated => true;

        public long Size => mother.Values.Length + father.Values.Length + colors.Size;

        public IMovingPicture Start(Dice dice) =>
            new PlayingLayers(this, new LayerPlace(mother, dice), new LayerPlace(father, dice));

        /// <summary>Lays the layers on each other.</summary>
        /// <param name="motherLeft">The pixel of the mother that is seen at the left edge.</param>
        /// <param name="motherTop">The pixel of the mother that is seen at the top edge.</param>
        /// <returns>Whether that has changed any pixel.</returns>
        public bool Lay(byte[] pixels, int motherLeft, int motherTop, int fatherLeft, int fatherTop)
        {
            uint difference = 0;
            for (int row = 0; row < height; row++)
            {
                Span<uint> target = MemoryMarshal.Cast<byte, uint>(pixels).Slice(row * width, width);
                ReadOnlySpan<byte> motherRow = Row(mother, motherTop + row);
                ReadOnlySpan<byte> fatherRow = Row(father, fatherTop + row);
                int motherColumn = motherLeft;
                int fatherColumn = fatherLeft;
                while (!target.IsEmpty)
                {
                    // As far as both go without beginning anew.
                    int count = Math.Min(
                        target.Length, Math.Min(mother.Width - motherColumn, father.Width - fatherColumn));
                    difference |= LayStretch(
                        target.Slice(0, count), motherRow.Slice(motherColumn), fatherRow.Slice(fatherColumn));
                    target = target.Slice(count);
                    motherColumn = (motherColumn + count) % mother.Width;
                    fatherColumn = (fatherColumn + count) % father.Width;
                }
            }

            return difference != 0;
        }

        private uint LayStretch(Span<uint> target, ReadOnlySpan<byte> motherPart, ReadOnlySpan<byte> fatherPart)
        {
            uint difference = 0;
            uint[] palette = colors.Pixels;
            for (int column = 0; column < target.Length; column++)
            {
                uint color = palette[(motherPart[column] + fatherPart[column]) / 2];
                difference |= target[column] ^ color;
                target[column] = color;
            }

            return difference;
        }

        private static ReadOnlySpan<byte> Row(Layer layer, int row) =>
            layer.Values.AsSpan(row % layer.Height * layer.Width, layer.Width);
    }
}
