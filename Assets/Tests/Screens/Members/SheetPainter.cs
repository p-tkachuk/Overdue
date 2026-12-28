using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Notes in words what is painted, and leaves out what nobody would see. A letter is 5 wide in "_anox10", and 6 in
    /// all other fonts.
    /// </summary>
    internal sealed class SheetPainter : IPainter, IPanels
    {
        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>Whether the fonts are there.</summary>
        public bool HasFonts { get; set; } = true;

        public int Height { get; set; } = 16;

        /// <summary>What somebody paints, from the back to the front, one line for each thing.</summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            words.Clear();
            var painted = new List<Cutout>();
            paint(painted);
            return painted.Select((one, at) => words.TryGetValue(at, out string said) ? said : Fill(one)).ToArray();
        }

        /// <summary>A bar in words: what it shows, its labels, its colours, and what is unusual in it.</summary>
        public static string Say(FigureBar bar)
        {
            bool hasLabels = bar.Figures != BarFigures.None;
            var said = new StringBuilder();
            bool isFilled = bar.IsFilled
                && (bar.IsFromBefore ? bar.Value > bar.Before : Math.Max(bar.Value, bar.Before) > 0f);
            Add(said, isFilled || hasLabels, $"{Of(bar.Value)} of {Of(bar.Most)}", $"none of {Of(bar.Most)}");
            Add(said, isFilled && bar.IsFromBefore, $" from {Of(bar.Before)}");
            Add(said, isFilled && !bar.IsFromBefore && bar.Before != bar.Value, $" before {Of(bar.Before)}");
            Add(said, bar.Mark > 0f, $" mark {Of(bar.Mark)}");
            bool isColored = isFilled && bar.Value > 0f || bar.Figures == BarFigures.Inside;
            Add(said, isColored, bar.Colors == BarColors.Own ? $" ({Of(bar.Shade)})" : $" {bar.Colors}");
            Add(said, bar.Title != null, $", {bar.Title} ({Color(bar.TitleColor)})");
            Add(said, bar.Title != null && bar.TitleFont != "_anox10", " in " + bar.TitleFont);
            Add(said, bar.Title != null && bar.IsTitleAbove, " above");
            Add(said, hasLabels, $", {bar.Figures}");
            bool isGraded = bar.Colors == BarColors.ByValue && bar.Grades != null;
            bool isBeside = hasLabels && bar.Figures != BarFigures.Inside;
            Add(said, isBeside && isGraded, " " + string.Join("/", bar.Grades ?? Array.Empty<string>()));
            Add(said, isBeside && !isGraded && bar.Word != null, " " + bar.Word);
            Add(said, isBeside && bar.HasArrows && (bar.Value != bar.Before || bar.Grown < 1f), " arrows");
            Add(said, !bar.HasFrame, ", no frame");
            Add(said, bar.IsLit, ", lit");
            Add(said, hasLabels && !bar.IsFilled && bar.Value > 0f, ", not filled");
            Add(said, isFilled && bar.HasLines, ", lines");
            Add(said, bar.IsUnknown, ", unknown");
            Add(said, bar.Grown != 1f, $", grown {Of(bar.Grown)}");
            return said.ToString();
        }

        public IFont Font(string name) => HasFonts ? new Letters(this, name) : null;

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"panel {Of(from)} size {Of(size)} {title ?? "without title"}"
                + $"{(isLit ? " lit" : string.Empty)}{(isCentered ? " centered" : string.Empty)}");

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => Note(to, $"bar {Of(from)}: {Say(bar)}");

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color) =>
            throw new NotSupportedException();

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
            throw new NotSupportedException();

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) => throw new NotSupportedException();

        public void ColumnName(List<Cutout> to, PanelColumn column) => throw new NotSupportedException();

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            throw new NotSupportedException();

        private static void Add(StringBuilder to, bool isSo, string said, string otherwise = "") =>
            to.Append(isSo ? said : otherwise);

        private static string Fill(in Cutout one) =>
            $"fill {Of(one.First.Place)} size {Of(one.Third.Place - one.First.Place)} ({Color(one.First.Color)})";

        private static string Of(Vector2 place) => $"{Of(place.X)},{Of(place.Y)}";

        private static string Of(float number) => number.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Of(BarShade shade) =>
            $"{Color(shade.Rim)}, {Color(shade.Between)}, {Color(shade.Middle)}";

        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            string all = string.Format(CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0}", whole.X, whole.Y, whole.Z);
            return color.W == 1f ? all : FormattableString.Invariant($"{all} alpha {color.W:0.00}");
        }

        private void Note(List<Cutout> to, string said)
        {
            words[to.Count] = said;
            to.Add(default);
        }

        private sealed class Letters : IFont
        {
            private readonly SheetPainter painter;
            private readonly string name;

            public Letters(SheetPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => painter.Height;

            public int Width(string text) => text.Length * (name == "_anox10" ? 5 : 6);

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y}: {text} ({Color(color)})");
                return Width(text);
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y} cut to {width}: {text} ({Color(color)})");
                return Math.Min(width, Width(text));
            }

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }
}
