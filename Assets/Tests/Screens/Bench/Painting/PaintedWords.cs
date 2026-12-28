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
    /// Notes in words what is painted. A letter is 5 wide in "_anox10", and 6 in all other fonts. The pictures of the
    /// bench lose the folder and the end of their names; one that is asked for with a size of its own says it.
    /// </summary>
    internal sealed class PaintedWords : IPainter, IPanels
    {
        private const string FOLDER = "graphics/interface/fatstat/", END = ".tga";

        private readonly Dictionary<int, string> words = new Dictionary<int, string>();

        /// <summary>Whether the fonts are there.</summary>
        public bool HasFonts { get; set; } = true;

        /// <summary>How high all fonts are.</summary>
        public int Height { get; set; } = 17;

        /// <summary>
        /// What somebody paints, from the back to the front, one line for each thing. In the list there is something of
        /// others already, which has to stay.
        /// </summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            words.Clear();
            var painted = new List<Cutout> { new Cutout(Vector2.One, Vector2.Zero, Vector4.One) };
            paint(painted);
            return painted.Select((one, at) => words.TryGetValue(at, out string said) ? said : Say(one)).Skip(1)
                .ToArray();
        }

        public IFont Font(string name) => HasFonts ? new Letters(this, name) : null;

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string stretched = size is Vector2 all ? $" size {Of(all)}" : string.Empty;
            Note(to, $"{Short(name)} {Of(from)}{stretched}{Color(color)}");
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null)
        {
            // The pictures of the bugs are 32 wide and high and the dots 8, so that this is the whole of them.
            Vector2 whole = new Vector2(name.Contains("fs_bug_node") ? 8f : 32f);
            bool isWhole = partFrom == Vector2.Zero && size == whole && !name.Contains("_select");
            string part = isWhole ? string.Empty : $" part {Of(partFrom)} size {Of(size)}";
            Note(to, $"{Short(name)} {Of(from)}{part}{Color(color ?? Vector4.One)}");
            return true;
        }

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"panel {Of(from)} size {Of(size)} {title ?? "without title"}"
                + $"{(isLit ? " lit" : string.Empty)}{(isCentered ? " centered" : string.Empty)}");

        public void Bar(List<Cutout> to, Vector2 from, FigureBar bar) => Note(to, $"bar {Of(from)}: {Say(bar)}");

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        public void Column(List<Cutout> to, PanelColumn column, bool hasPicture) => throw new NotSupportedException();

        public void ColumnName(List<Cutout> to, PanelColumn column) => throw new NotSupportedException();

        public void HelpLine(List<Cutout> to, string font, string text, Vector4 color) =>
            throw new NotSupportedException();

        // Not what a bar without figures does not show.
        private static string Say(FigureBar bar)
        {
            var said = new StringBuilder($"{Of(bar.Value)} of {Of(bar.Most)}, before {Of(bar.Before)}, ");
            said.Append($"mark {Of(bar.Mark)}, {bar.Colors}, {bar.Title} in {bar.TitleFont}{Color(bar.TitleColor)}");
            string[] unusual =
            {
                bar.Figures == BarFigures.None ? null : "figures " + bar.Figures, bar.IsTitleAbove ? "above" : null,
                bar.HasFrame ? null : "no frame", bar.IsLit ? "lit" : null, bar.IsFilled ? null : "not filled",
                bar.IsFromBefore ? "from before" : null, bar.HasLines ? "lines" : null,
                bar.IsUnknown ? "unknown" : null, bar.Grown == 1f ? null : "grown " + Of(bar.Grown),
            };
            return said.Append(string.Concat(unusual.Where(one => one != null).Select(one => ", " + one))).ToString();
        }

        // A rectangle in one colour, or a band with a colour at each end.
        private static string Say(Cutout one)
        {
            if (one.Picture != null)
            {
                return "a picture from elsewhere";
            }

            CutoutCorner[] corners = { one.First, one.Second, one.Third, one.Fourth };
            Vector2 from = one.First.Place, to = one.Third.Place;
            if (corners.All(corner => corner.Color == one.First.Color)
                && one.Second.Place == new Vector2(to.X, from.Y) && one.Fourth.Place == new Vector2(from.X, to.Y))
            {
                return $"fill {Of(from)} size {Of(to - from)}{Color(one.First.Color)}";
            }

            return "band " + string.Join("; ", corners.Select(corner => Of(corner.Place) + Color(corner.Color)));
        }

        private static string Short(string name) =>
            name.StartsWith(FOLDER) && name.EndsWith(END)
                ? name.Substring(FOLDER.Length, name.Length - FOLDER.Length - END.Length) : name;

        private static string Of(Vector2 place) => $"{Of(place.X)},{Of(place.Y)}";

        private static string Of(float number) => number.ToString("0.###", CultureInfo.InvariantCulture);

        // Nothing for white.
        private static string Color(in Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            string all = string.Format(CultureInfo.InvariantCulture, "{0:0} {1:0} {2:0}", whole.X, whole.Y, whole.Z);
            string alpha = color.W == 1f ? string.Empty : FormattableString.Invariant($"alpha {color.W:0.00}");
            string both = all == "255 255 255" ? alpha : $"{all} {alpha}".Trim();
            return both.Length == 0 ? string.Empty : $" ({both})";
        }

        private void Note(List<Cutout> to, string said)
        {
            words[to.Count] = said;
            to.Add(default);
        }

        private sealed class Letters : IFont
        {
            private readonly PaintedWords painter;
            private readonly string name;

            public Letters(PaintedWords painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => painter.Height;

            public int Width(string text) => text.Length * (name == "_anox10" ? 5 : 6);

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{name} {x},{y}: {text}{Color(color)}");
                return Width(text);
            }

            public void Middle(
                List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                painter.Note(to, $"{name} in {x},{y} size {width},{height}: {text}{Color(color)}");

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }
}
