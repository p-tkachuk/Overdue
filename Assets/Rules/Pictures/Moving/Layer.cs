using System;
using System.IO;
using Overdue.Basics;
using Overdue.Chance;

namespace Overdue.Pictures
{
    /// <summary>One of two pictures that move through each other: a byte for each pixel, and how it moves.</summary>
    internal sealed class Layer
    {
        private readonly Func<Dice, LayerDrift> start;

        /// <param name="start">Begins to move it. Each that is made moves for itself.</param>
        /// <exception cref="InvalidDataException">The picture is neither grey nor has a palette.</exception>
        public Layer(StillPicture picture, Func<Dice, LayerDrift> start)
        {
            FormatGuard.Require(
                picture.Channels == Channels.Grey || picture.Channels == Channels.Palette,
                "A layer is neither grey nor has a palette.");
            this.start = start;
            Width = picture.Picture.Width;
            Height = picture.Picture.Height;
            Values = picture.Picture.Numbers ?? Brightness(picture.Picture.Pixels);
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>The byte of each pixel, the top row first.</summary>
        public byte[] Values { get; }

        public LayerDrift Start(Dice dice) => start(dice);

        // The three colours of a grey pixel are the same.
        private static byte[] Brightness(byte[] pixels)
        {
            var values = new byte[pixels.Length / Picture.PIXEL_SIZE];
            for (int pixel = 0; pixel < values.Length; pixel++)
            {
                values[pixel] = pixels[pixel * Picture.PIXEL_SIZE];
            }

            return values;
        }
    }
}
