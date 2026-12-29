using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;
using UnityEngine;

namespace Overdue.Tests
{
    /// <summary>Pictures that are made up, by their names. Those of other names are not there.</summary>
    internal sealed class MadeUpPictures : IKept<Picture>
    {
        private readonly Dictionary<string, Picture> all = new Dictionary<string, Picture>();

        /// <summary>What was asked for ahead, and whether it has been read.</summary>
        public HashSet<string> AskedAhead { get; } = new HashSet<string>();

        public bool IsReady { get; set; } = true;

        public bool IsRead(string path) => IsReady;

        public Picture Get(string path) => all.TryGetValue(path, out Picture picture) ? picture : null;

        public void Ahead(string path) => AskedAhead.Add(path);

        public void Add(string name, Picture picture) => all[name] = picture;

        /// <summary>One colour everywhere.</summary>
        public static Picture Plain(Color32 color, int size = 8) => Of(size, size, (across, down) => color);

        /// <summary>
        /// As red as a place is far to the right, and as green as it is far down: so a colour tells which place of the
        /// picture is seen.
        /// </summary>
        public static Picture Places(int size = 64) => Of(size, size, (across, down) => new Color32(
            (byte)((across + 0.5f) / size * 255), (byte)((down + 0.5f) / size * 255), 0, 255));

        /// <summary>A quarter each: top left, top right, bottom left, bottom right.</summary>
        public static Picture Quarters(int size, Color32 first, Color32 second, Color32 third, Color32 fourth) =>
            Of(size, size, (across, down) => down < size / 2 ? (across < size / 2 ? first : second)
                : across < size / 2 ? third : fourth);

        /// <summary>The colours beside each other, the first one on the left.</summary>
        public static Picture Stripes(int size, params Color32[] colors) =>
            Of(size, size, (across, down) => colors[across * colors.Length / size]);

        /// <summary>The colours below each other, the first one at the top.</summary>
        public static Picture Rows(int size, params Color32[] colors) =>
            Of(size, size, (across, down) => colors[down * colors.Length / size]);

        public static Picture Of(int width, int height, Func<int, int, Color32> colorAt, IMovement movement = null)
        {
            byte[] pixels = Enumerable.Range(0, width * height).SelectMany(at =>
            {
                Color32 color = colorAt(at % width, at / width);
                return new[] { color.r, color.g, color.b, color.a };
            }).ToArray();
            return new Picture(width, height, pixels, pixels.Where((_, at) => at % 4 == 3).Any(alpha => alpha < 255),
                null, movement);
        }

        /// <summary>A picture that counts as a moving one but stays as it is.</summary>
        public static Picture Unmoved(Picture picture, bool isSmooth, bool isRepeated = true) => new Picture(
            picture.Width, picture.Height, picture.Pixels, picture.HasAlpha, null,
            new Stillness(picture, isSmooth, isRepeated));

        private sealed class Stillness : IMovement, IMovingPicture
        {
            public Stillness(Picture picture, bool isSmooth, bool isRepeated)
            {
                Pixels = picture.Pixels;
                IsSmooth = isSmooth;
                IsRepeated = isRepeated;
            }

            public bool IsSmooth { get; }

            public bool IsRepeated { get; }

            public long Size => 0;

            public byte[] Pixels { get; }

            public IMovingPicture Start(Dice dice) => this;

            public bool Advance(float seconds) => false;

            public bool GoTo(int frame) => false;
        }

        /// <summary>
        /// A picture that is one grey, brighter by 100 for each second it has been moved on; it begins with 50.
        /// </summary>
        public sealed class Brightening : IMovement, IMovingPicture
        {
            private const int SIZE = 8;

            private float seconds;

            public bool IsSmooth => true;

            public bool IsRepeated => true;

            public long Size => 0;

            public byte[] Pixels { get; } = new byte[SIZE * SIZE * Picture.PIXEL_SIZE];

            /// <summary>How often it was begun, and how often moved on.</summary>
            public int Starts { get; private set; }

            public int Moves { get; private set; }

            public Picture Still() => Of(SIZE, SIZE, (across, down) => new Color32(50, 50, 50, 255), this);

            public IMovingPicture Start(Dice dice)
            {
                Starts++;
                Fill();
                return this;
            }

            public bool Advance(float passed)
            {
                Moves++;
                seconds += passed;
                Fill();
                return passed > 0;
            }

            public bool GoTo(int frame) => false;

            private void Fill()
            {
                for (int at = 0; at < Pixels.Length; at++)
                {
                    Pixels[at] = at % 4 == 3 ? (byte)255 : (byte)Mathf.RoundToInt(50 + seconds * 100);
                }
            }
        }
    }
}
