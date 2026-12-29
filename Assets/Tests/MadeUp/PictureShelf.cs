using System;
using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>Made-up pictures by their paths, and fonts among them.</summary>
    internal sealed class PictureShelf : IKept<Picture>
    {
        public const int SHEET = 256;

        /// <summary>The number of a font's pixels that are not there.</summary>
        public const byte NOTHING = 255;

        /// <summary>The number of white pixels in made-up fonts.</summary>
        public const byte WHITE = 1;

        /// <summary>The number of black pixels.</summary>
        public const byte BLACK = 2;

        private const int CELL = 16;

        private readonly Dictionary<string, Picture> pictures =
            new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        public Picture this[string path] => pictures[path];

        public Picture Get(string path) => pictures.TryGetValue(path, out Picture picture) ? picture : null;

        public void Ahead(string path)
        {
        }

        /// <summary>The path of a picture; null for one that is not from here.</summary>
        public string NameOf(Picture picture)
        {
            foreach (KeyValuePair<string, Picture> one in pictures)
            {
                if (one.Value == picture)
                {
                    return one.Key;
                }
            }

            return null;
        }

        public void Set(string path, Picture picture) => pictures[path] = picture;

        public Picture Add(string path, int width, int height, bool isMoving = false)
        {
            var picture = new Picture(
                width, height, new byte[width * height * Picture.PIXEL_SIZE], true, null,
                isMoving ? new CountedMovement() : null);
            pictures[path] = picture;
            return picture;
        }

        /// <summary>Adds a font in which every letter from "!" on is a full block of one size.</summary>
        public Picture AddFont(string name, int width, int height) =>
            AddFont(name, letter => letter > ' ' ? (width, height) : (0, 0));

        /// <summary>Adds a font by the size of each letter, white from the upper left corner of its cell.</summary>
        public Picture AddFont(string name, Func<char, (int Width, int Height)> sizes) =>
            AddSheet(name, (letter, x, y) => x < sizes(letter).Width && y < sizes(letter).Height ? WHITE : NOTHING);

        /// <summary>Adds a font pixel by pixel, by the numbers of the colours.</summary>
        public Picture AddSheet(string name, Func<char, int, int, byte> pixels, int height = SHEET)
        {
            var numbers = new byte[SHEET * height];
            var colors = new byte[numbers.Length * Picture.PIXEL_SIZE];
            for (int at = 0; at < numbers.Length; at++)
            {
                int x = at % SHEET, y = at / SHEET;
                numbers[at] = pixels((char)(y / CELL * CELL + x / CELL), x % CELL, y % CELL);
                byte color = numbers[at] == BLACK ? (byte)0 : (byte)255;
                colors.AsSpan(at * Picture.PIXEL_SIZE, 3).Fill(color);
                colors[at * Picture.PIXEL_SIZE + 3] = 255;
            }

            var picture = new Picture(SHEET, height, colors, false, numbers);
            pictures[$"graphics/fonts/{name}.pcx"] = picture;
            return picture;
        }

        /// <summary>A movement whose first pixel counts the milliseconds, up to 255.</summary>
        private sealed class CountedMovement : IMovement, IMovingPicture
        {
            private float seconds;

            public bool IsSmooth => false;

            public bool IsRepeated => false;

            public long Size => 0;

            public byte[] Pixels { get; } = new byte[Picture.PIXEL_SIZE];

            public IMovingPicture Start(Dice dice) => new CountedMovement();

            public bool Advance(float passed)
            {
                seconds += passed;
                Pixels[0] = (byte)Math.Min(255.0, Math.Round(seconds * 1000f));
                return true;
            }

            /// <summary>There are 200 frames, and going to one leaves its number in the first pixel.</summary>
            public bool GoTo(int frame)
            {
                if (frame < 0 || frame >= 200)
                {
                    return false;
                }

                Pixels[0] = (byte)frame;
                return true;
            }
        }
    }
}
