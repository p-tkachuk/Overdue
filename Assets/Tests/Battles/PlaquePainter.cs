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
    /// Notes in words what is painted out of pictures. "_anox10" is 12 high, every other font 9, and a letter is 7 wide
    /// in each.
    /// </summary>
    internal sealed class PlaquePainter : IPainter, IPanels
    {
        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>The files and fonts that are not there.</summary>
        public HashSet<string> Missing { get; } = new HashSet<string>();

        /// <summary>What was painted but for colours alone, from the back to the front.</summary>
        public string[] Lines => words.OrderBy(one => one.Key).Select(one => one.Value).ToArray();

        /// <summary>The colours alone that lie under the pictures of the plaques.</summary>
        public Cutout[] Under { get; private set; } = Array.Empty<Cutout>();

        /// <summary>The colours alone that lie over them.</summary>
        public Cutout[] Over { get; private set; } = Array.Empty<Cutout>();

        public void Paint(Action<List<Cutout>> screen)
        {
            words.Clear();
            var painted = new List<Cutout>();
            screen(painted);
            int[] plaques =
                words.Where(one => one.Value.Contains("battle_plaque.tga")).Select(one => one.Key).ToArray();
            int first = plaques.Length == 0 ? int.MaxValue : plaques.Min();
            Cutout[] Fills(Func<int, bool> isWanted) =>
                painted.Where((_, at) => isWanted(at) && !words.ContainsKey(at)).ToArray();

            Under = Fills(at => at < first);
            Over = Fills(at => at > first);
        }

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
            Note(to, $"{name} {Of(from)}{stretched}{(color == Vector4.One ? string.Empty : " coloured")}");
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            Vector4 with = color ?? Vector4.One;
            Note(to, $"{name} {Of(from)} of {Of(partFrom)} size {Of(size)} {PlaqueCanvas.Hex(with)}"
                + string.Format(CultureInfo.InvariantCulture, " alpha {0:0.##}", with.W));
            return true;
        }

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) => Note(
            to, string.IsNullOrEmpty(text) ? "line" : $"line {font} {PlaqueCanvas.Hex(color)} {text}");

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

        private static string Of(Vector2 place) =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1}", place.X, place.Y);

        private sealed class Letters : IFont
        {
            private const int WIDTH = 7;

            private readonly PlaquePainter painter;
            private readonly string name;

            public Letters(PlaquePainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => name == "_anox10" ? 12 : 9;

            public int Width(string text) => text.Length * WIDTH;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y} {PlaqueCanvas.Hex(color)} {text}");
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
