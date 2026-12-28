using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Notes in words what is painted. A letter is 5 wide in "_anox10", and 6 in all other fonts.</summary>
    internal sealed class PagePainter : IPainter, IPanels
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>Whether the fonts are there.</summary>
        public bool HasFonts { get; set; } = true;

        /// <summary>What somebody paints, from the back to the front, one line for each thing.</summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            words.Clear();
            var painted = new List<Cutout>();
            paint(painted);
            return painted.Select((one, at) => words.TryGetValue(at, out string said) ? said : Fill(one)).ToArray();
        }

        public IFont Font(string name) => HasFonts ? new Letters(this, name) : null;

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string shown = name.Replace(FOLDER, string.Empty).Replace(".tga", string.Empty);
            Note(to, $"{shown} {Of(from)} size {(size == null ? "own" : Of(size.Value))}{Colored(color)}");
            return true;
        }

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"panel {Of(from)} size {Of(size)} {title ?? "without title"}"
                + $"{(isLit ? " lit" : string.Empty)}{(isCentered ? " centered" : string.Empty)}");

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
            throw new NotSupportedException();

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) => throw new NotSupportedException();

        public void ColumnName(List<Cutout> to, PanelColumn column) => throw new NotSupportedException();

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            throw new NotSupportedException();

        // A colour, or one at each side.
        private static string Fill(in Cutout one)
        {
            string left = Color(one.First.Color), right = Color(one.Second.Color);
            bool isEven = left == Color(one.Fourth.Color) && right == Color(one.Third.Color);
            return $"{(isEven ? "fill" : "uneven fill")} {Of(one.First.Place)} to {Of(one.Third.Place)}"
                + $" ({left}{(left == right ? string.Empty : " to " + right)})";
        }

        private static string Of(Vector2 place) =>
            string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##}", place.X, place.Y);

        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            string all = string.Format(CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0}", whole.X, whole.Y, whole.Z);
            return color.W == 1f ? all : FormattableString.Invariant($"{all} alpha {color.W:0.00}");
        }

        private static string Colored(in Vector4 color) => color == Vector4.One ? string.Empty : $" ({Color(color)})";

        private void Note(List<Cutout> to, string said)
        {
            words[to.Count] = said;
            to.Add(default);
        }

        private sealed class Letters : IFont
        {
            private readonly PagePainter painter;
            private readonly string name;

            public Letters(PagePainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => 16;

            public int Width(string text) => text.Length * (name == "_anox10" ? 5 : 6);

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y}: {text}{Colored(color)}");
                return Width(text);
            }

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                painter.Note(to, $"{name} in the middle of {x},{y} size {width},{height}: {text}{Colored(color)}");

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }
}
