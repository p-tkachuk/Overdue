using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Has every picture and every font but those in <see cref="Missing"/>, and says in words what a list of cutouts
    /// shows. A picture is 64 by 32, a letter 7 wide, a line 14 high.
    /// </summary>
    internal sealed class MarkPainter : IPainter
    {
        public const int LINE_HEIGHT = 14;

        private const int WIDTH = 64;
        private const int HEIGHT = 32;
        private const int LETTER = 7;

        private readonly Dictionary<string, Picture> pictures = new Dictionary<string, Picture>();
        private readonly Dictionary<Picture, string> names = new Dictionary<Picture, string>();

        /// <summary>Files and fonts by name.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        /// <summary>
        /// Each cutout in a line: the name of the picture, or the font and the text; where it is; "mirrored"; and the
        /// colour, unless it is white and opaque.
        /// </summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            var painted = new List<Cutout>();
            paint(painted);
            return painted.Select(Word).ToArray();
        }

        public IFont Font(string name) => Missing.Contains(name) ? null : new Letters(this, name);

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            if (Missing.Contains(name))
            {
                return false;
            }

            Add(to, name, from, size ?? new Vector2(WIDTH, HEIGHT), color);
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
            throw new NotSupportedException();

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        private void Add(List<Cutout> to, string name, Vector2 from, Vector2 size, Vector4 color)
        {
            if (!pictures.TryGetValue(name, out Picture picture))
            {
                var pixels = new byte[WIDTH * HEIGHT * Overdue.Pictures.Picture.PIXEL_SIZE];
                picture = new Picture(WIDTH, HEIGHT, pixels, false);
                pictures.Add(name, picture);
                names.Add(picture, name);
            }

            to.Add(new Cutout(picture, from, from + size, color));
        }

        private string Word(Cutout one)
        {
            Vector2 from = one.First.Place;
            Vector2 to = one.Third.Place;
            Vector4 color = one.First.Color;
            string shown = color == Vector4.One
                ? string.Empty
                : FormattableString.Invariant($" {color.X:0.##} {color.Y:0.##} {color.Z:0.##} {color.W:0.00}")
                    .Replace("-0.00", "0.00");
            if (one.Picture == null)
            {
                return (one.IsFree ? "over all" : "box") + shown;
            }

            // Mirrored by its part or by its corners, which looks the same.
            bool isMirrored = one.PartFrom.X > one.PartTo.X != from.X > to.X;
            Vector2 corner = Vector2.Min(from, to);
            return FormattableString.Invariant($"{names[one.Picture]} {corner.X},{corner.Y}")
                + (isMirrored ? " mirrored" : string.Empty) + shown;
        }

        private sealed class Letters : IFont
        {
            private readonly MarkPainter painter;
            private readonly string name;

            public Letters(MarkPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => LINE_HEIGHT;

            public int Width(string text) => text.Length * LETTER;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Add(to, $"{name} \"{text}\"", new Vector2(x, y), new Vector2(Width(text), Height), color);
                return Width(text);
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                throw new NotSupportedException();
        }
    }
}
