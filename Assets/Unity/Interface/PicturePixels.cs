using System;
using Overdue.Pictures;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// Makes the pixels of a picture that stands still ready to be drawn: those that are not to be seen get an alpha of
    /// 0, and the colour of what is seen beside them, which shows when the picture is drawn smoothly.
    /// </summary>
    internal static class PicturePixels
    {
        // The number of a palette's colour that is not seen.
        private const byte UNSEEN = 255;

        private const int ALPHA = 3;

        /// <returns>
        /// In the order of <see cref="Picture.Pixels"/>, and that array itself when nothing in it had to change.
        /// </returns>
        public static byte[] Of(Picture picture)
        {
            byte[] pixels = Hide(picture);
            if (!HasUnseen(pixels))
            {
                return pixels;
            }

            if (pixels == picture.Pixels)
            {
                pixels = (byte[])pixels.Clone();
            }

            ColorUnseen(pixels, picture.Width, picture.Height);
            return pixels;
        }

        private static byte[] Hide(Picture picture)
        {
            byte[] numbers = picture.Numbers;
            if (numbers == null || Array.IndexOf(numbers, UNSEEN) < 0)
            {
                return picture.Pixels;
            }

            var pixels = (byte[])picture.Pixels.Clone();
            for (int index = 0; index < numbers.Length; index++)
            {
                if (numbers[index] == UNSEEN)
                {
                    pixels[index * Picture.PIXEL_SIZE + ALPHA] = 0;
                }
            }

            return pixels;
        }

        private static bool HasUnseen(byte[] pixels)
        {
            for (int at = ALPHA; at < pixels.Length; at += Picture.PIXEL_SIZE)
            {
                if (pixels[at] == 0)
                {
                    return true;
                }
            }

            return false;
        }

        // It takes colours only from those that are seen and changes only the others, so the order is all the same.
        private static void ColorUnseen(byte[] pixels, int width, int height)
        {
            int row = width * Picture.PIXEL_SIZE;
            for (int down = 0; down < height; down++)
            {
                for (int across = 0; across < width; across++)
                {
                    int at = down * row + across * Picture.PIXEL_SIZE;
                    if (pixels[at + ALPHA] == 0)
                    {
                        var mean = new Mean(pixels);
                        mean.Add(at - Picture.PIXEL_SIZE, across > 0);
                        mean.Add(at + Picture.PIXEL_SIZE, across < width - 1);
                        mean.Add(at - row, down > 0);
                        mean.Add(at + row, down < height - 1);
                        mean.Write(at);
                    }
                }
            }
        }

        /// <summary>That of the colours of some pixels.</summary>
        private struct Mean
        {
            private readonly byte[] pixels;
            private int red;
            private int green;
            private int blue;
            private int count;

            public Mean(byte[] pixels)
                : this() => this.pixels = pixels;

            /// <summary>Takes one in if it is there and seen.</summary>
            public void Add(int at, bool isThere)
            {
                if (isThere && pixels[at + ALPHA] != 0)
                {
                    red += pixels[at];
                    green += pixels[at + 1];
                    blue += pixels[at + 2];
                    count++;
                }
            }

            /// <summary>Gives a pixel this colour. Without any it keeps its own.</summary>
            public void Write(int at)
            {
                if (count > 0)
                {
                    pixels[at] = Share(red);
                    pixels[at + 1] = Share(green);
                    pixels[at + 2] = Share(blue);
                }
            }

            private byte Share(int sum) => (byte)((sum + count / 2) / count);
        }
    }
}
