using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Notes in words what is painted. A letter is 5 wide in each font.</summary>
    internal sealed class MenuPainter : IPainter, IPanels
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        private readonly List<string> words = new List<string>();

        /// <summary>What a list holds, from the back to the front, one line for each thing.</summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            words.Clear();
            var painted = new List<Cutout>();
            paint(painted);
            return painted.Select((one, at) => at < words.Count && words[at] != null
                ? words[at]
                : $"fill {Of(one.First.Place)} {Of(one.Third.Place)}: {Color(one.First.Color)}").ToArray();
        }

        public IFont Font(string name) => new Letters(this, name);

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string sized = size == null ? string.Empty : $" size {Of(size.Value)}";
            Note(to, $"{Short(name)} {Of(from)}{sized}{Colored(color)}");
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            Note(to, $"{Short(name)} {Of(from)} cut {Of(size)}{(partFrom == Vector2.Zero ? string.Empty : "?")}");
            return true;
        }

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            Note(to, $"help {font} {(string.IsNullOrEmpty(text) ? "-" : text)}{Colored(color)}");

        /// <summary>Adds something that is only told in words.</summary>
        public void Note(List<Cutout> to, string said)
        {
            while (words.Count < to.Count)
            {
                words.Add(null);
            }

            words.Add(said);
            to.Add(default);
        }

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) => throw new NotSupportedException();

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) => throw new NotSupportedException();

        public void ColumnName(List<Cutout> to, PanelColumn column) => throw new NotSupportedException();

        private static string Short(string name) =>
            name.Trim('/').ToLowerInvariant().Replace(FOLDER, string.Empty).Replace(".tga", string.Empty);

        private static string Of(Vector2 place) =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1}", place.X, place.Y);

        private static string Colored(in Vector4 color) => color == Vector4.One ? string.Empty : $" ({Color(color)})";

        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            return string.Format(
                CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0} {3:0}", whole.X, whole.Y, whole.Z, whole.W);
        }

        private sealed class Letters : IFont
        {
            private const int WIDTH = 5;

            private readonly MenuPainter painter;
            private readonly string name;

            public Letters(MenuPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => 12;

            public int Width(string text) => text.Length * WIDTH;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"line {name} {x},{y}: {text}{Colored(color)}");
                return Width(text);
            }

            public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                painter.Note(to, $"middle {name} {x},{y} in {width},{height}: {text}{Colored(color)}");

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }
}
