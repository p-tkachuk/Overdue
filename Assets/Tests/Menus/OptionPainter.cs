using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Notes in words what is painted. "_main12" is 14 high, "_anox10" 10, "_anox6" 8 and all others 9. A letter is 6
    /// wide in each. A text that flows gets a new line at each "/" in it.
    /// </summary>
    internal sealed class OptionPainter : IPainter, IPanels
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>Whether the fonts are there.</summary>
        public bool HasFonts { get; set; } = true;

        /// <summary>What a list holds, from the back to the front, one line for each thing.</summary>
        public string[] Read(List<Cutout> painted) => painted.Select((one, at) => words.TryGetValue(at, out string said)
            ? said
            : one.Picture == null
                ? $"fill {Of(one.First.Place)} {Of(one.Third.Place)}: {Color(one.First.Color)}"
                : $"shot {one.Picture.Width} {Of(one.First.Place)} {Of(one.Third.Place)}: {Color(one.First.Color)}")
            .ToArray();

        public void Forget() => words.Clear();

        public IFont Font(string name) => HasFonts ? new Letters(this, name) : null;

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string wanted = size == null ? "own" : Of(size.Value);
            Note(to, $"picture {Short(name)} {Of(from)} size {wanted}: {Color(color)}");
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            Note(to, $"part {Short(name)} {Of(from)} of {Of(partFrom)} size {Of(size)}: {Color(color ?? Vector4.One)}");
            return true;
        }

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"panel {Of(from)} size {Of(size)}{(title == null ? string.Empty : " " + title)}"
                + $"{(isLit ? " lit" : string.Empty)}{(isCentered ? " centered" : string.Empty)}");

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) =>
            Note(to, $"column {Of(column.From)} size {Of(column.Size)} "
                + $"{(hasPicture ? "picture " + column.Picture : "no picture")}{Looks(column)}");

        public void ColumnName(List<Cutout> to, PanelColumn column) =>
            Note(to, $"name {column.Name} {Of(column.From)}{Looks(column)}");

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            throw new NotSupportedException();

        private static string Looks(PanelColumn column) =>
            (column.IsChosen ? " chosen" : string.Empty) + (column.IsDim ? " dim" : string.Empty);

        private static string Short(string name) =>
            name.Trim('/').ToLowerInvariant().Replace(FOLDER, string.Empty);

        private static string Of(Vector2 place) =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1}", place.X, place.Y);

        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            return color == Vector4.One ? "white" : string.Format(
                CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0} {3:0}", whole.X, whole.Y, whole.Z, whole.W);
        }

        private void Note(List<Cutout> to, string said)
        {
            words[to.Count] = said;
            to.Add(default);
        }

        private sealed class Letters : IFont
        {
            private const int WIDTH = 6;

            private readonly OptionPainter painter;
            private readonly string name;

            public Letters(OptionPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => name switch { "_main12" => 14, "_anox10" => 10, "_anox6" => 8, _ => 9 };

            public int Width(string text) => text.Length * WIDTH;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"line {name} {x},{y}: {text}{Colored(color)}");
                return Width(text);
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color)
            {
                painter.Note(to, $"cut {name} {x},{y} in {width}: {text}{Colored(color)}");
                return text.Length;
            }

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                painter.Note(to, $"middle {name} {x},{y} in {width},{height}: {text}{Colored(color)}");

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue)
            {
                painter.Note(
                    to, $"flow {name} {room.X},{room.Y} from {room.Left} to {room.Right}: {text}{Colored(color)}");
                return room.Y + (Height + 1) * text.Split('/').Length;
            }

            private static string Colored(in Vector4 color) =>
                color == Vector4.One ? string.Empty : $" ({Color(color)})";
        }
    }
}
