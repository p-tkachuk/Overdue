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
    /// Notes in words what is painted. "_main12" and "anoxthin" are 13 high, "_anox10" 12 and all others 9. A letter is
    /// 7 wide in each.
    /// </summary>
    internal sealed class ShopPainter : IPainter, IPanels
    {
        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>The files that are not there.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        /// <summary>What was painted, from the back to the front, one line for each thing.</summary>
        public string[] Read(List<Cutout> painted) => painted.Select((one, at) => words.TryGetValue(at, out string said)
            ? said
            : one.IsFree
                ? "all over: " + Color(one.First.Color)
                : $"fill {Of(one.First.Place)} to {Of(one.Third.Place)}: {Color(one.First.Color)}").ToArray();

        public void Forget() => words.Clear();

        public void Note(List<Cutout> to, string said)
        {
            words[to.Count] = said;
            to.Add(default);
        }

        public IFont Font(string name) => Missing.Contains(name) ? null : new Letters(this, name);

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            if (Missing.Contains(name))
            {
                return false;
            }

            string stretched = size is Vector2 wanted ? " stretched " + Of(wanted) : string.Empty;
            Note(to, $"picture {name} {Of(from)}{stretched}");
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            Note(to, $"part {name} {Of(from)} of {Of(partFrom)} size {Of(size)}");
            return true;
        }

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"{(isLit ? "lit " : string.Empty)}{(title == null ? "thin" : "thick")} frame {Of(from)} "
                + $"size {Of(size)}{title}");

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) => throw new NotSupportedException();

        public void ColumnName(List<Cutout> to, PanelColumn column) => throw new NotSupportedException();

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            throw new NotSupportedException("The line of help of a shop is shorter than that of the menus.");

        private static string Of(Vector2 place) =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1}", place.X, place.Y);

        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            string name = string.Format(CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0}", whole.X, whole.Y, whole.Z);
            return color.W == 1f ? name : name + " and not full";
        }

        private sealed class Letters : IFont
        {
            private const int WIDTH = 7;

            private readonly ShopPainter painter;
            private readonly string name;

            public Letters(ShopPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => name switch { "_main12" => 13, "anoxthin" => 13, "_anox10" => 12, _ => 9 };

            public int Width(string text) => text.Length * WIDTH;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y} {text}: {Color(color)}");
                return Width(text);
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) => Line(
                to, text.Substring(0, Math.Min(text.Length, width / WIDTH)), x, y, color);

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue)
            {
                painter.Note(
                    to, $"{name} {room.X},{room.Y} from {room.Left} to {room.Right}, last {room.Last}, {text}: "
                        + Color(color));
                return room.Y;
            }

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                throw new NotSupportedException();
        }
    }
}
