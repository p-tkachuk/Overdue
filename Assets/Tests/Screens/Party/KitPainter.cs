using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Screens;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Says in words what is painted: "fs_bar 105,210", "small 'Bo' 61,272 white", "panel 'Bo' 56,270 275x153". A
    /// letter of the small font is 5 wide, one of the large font 7. The small font is 9 high, the large one 12, the
    /// thin one 15.
    /// </summary>
    internal sealed class KitPainter : IPainter, IPanels, IMemberSheets
    {
        // Whatever this class adds to a list has its number there, and a place below the screen.
        private const float BELOW = -100f;
        private const string FOLDER = "graphics/interface/fatstat/", END = ".tga";

        private readonly List<string> said = new List<string>();
        private readonly Dictionary<string, KitFont> fonts;

        public KitPainter()
        {
            fonts = new Dictionary<string, KitFont>
            {
                ["_anox10"] = new KitFont(this, "small", 5, 9),
                ["_main12"] = new KitFont(this, "large", 7, 12),
                ["_standardthin"] = new KitFont(this, "thin", 4, 15),
            };
        }

        public NumberSlider Shields { get; } = new NumberSlider(363, 218) { Width = 274, Height = 16 };

        /// <summary>Whether it has any font.</summary>
        public bool HasFonts { get; set; } = true;

        /// <summary>Whom the sheets show, and what they compare: "Rho, Rho+Hat at Aux"; "nobody".</summary>
        public string Shown { get; private set; } = "nobody";

        /// <summary>How often they were asked to show somebody, and for a frame.</summary>
        public (int Shows, int Frames) Times { get; private set; }

        /// <summary>Has something paint into a list, and says what is in it then.</summary>
        public string[] Read(Action<List<Cutout>> paint)
        {
            said.Clear();
            var to = new List<Cutout>();
            paint(to);
            return to.Select(one => one.First.Place.Y == BELOW ? said[(int)one.First.Place.X] : Fill(one)).ToArray();
        }

        public IFont Font(string name) => HasFonts && fonts.TryGetValue(name, out KitFont font) ? font : null;

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string word = name.Replace(FOLDER, string.Empty).Replace(END, string.Empty);
            Note(to, $"{word} {from.X},{from.Y}" + (size == null && color == Vector4.One ? string.Empty : " wrong"));
            return true;
        }

        public void Panel(
            List<Cutout> to, Vector2 from, Vector2 size, string title = null, bool isLit = false,
            bool isCentered = false) =>
            Note(to, $"panel '{title}' {from.X},{from.Y} {size.X}x{size.Y}{(isLit ? " lit" : string.Empty)}");

        public void Show(Story story, Member member)
        {
            Shown = member == null ? "nobody" : member.Name;
            Times = (Times.Shows + 1, Times.Frames);
        }

        public void Compare(Member changed, Slot slot) =>
            Shown = Shown.Split(',')[0] + (changed == null ? string.Empty : $", {changed.Name} at {slot}");

        public void Frame() => Times = (Times.Shows, Times.Frames + 1);

        public void PaintFigures(List<Cutout> to) => Note(to, "figures");

        public void PaintSkills(List<Cutout> to) => Note(to, "skills");

        public void PaintParty(List<Cutout> to, Story story) => Note(to, story == null ? "wrong" : "party");

        public void PaintGauges(List<Cutout> to, Vector2 from, Member member) =>
            Note(to, $"gauges {from.X},{from.Y} {member.Name}");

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

        private static string Fill(Cutout one)
        {
            Vector2 from = one.First.Place, size = one.Third.Place - from;
            return $"{Color(one.First.Color)} {from.X},{from.Y} {size.X}x{size.Y}";
        }

        private static string Color(Vector4 color)
        {
            Vector4 whole = color * 255f;
            string all = string.Join(" ", new[] { whole.X, whole.Y, whole.Z, whole.W }.Select(one => MathF.Round(one)));
            return all switch
            {
                "255 255 255 255" => "white",
                "0 240 255 255" => "cyan",
                "1 1 1 255" => "black",
                _ => all,
            };
        }

        private void Note(List<Cutout> to, string what)
        {
            to.Add(new Cutout(new Vector2(said.Count, BELOW), Vector2.Zero, Vector4.One));
            said.Add(what);
        }

        private sealed class KitFont : IFont
        {
            private readonly KitPainter painter;
            private readonly string word;
            private readonly int width;

            public KitFont(KitPainter painter, string word, int width, int height)
            {
                (this.painter, this.word, this.width, Height) = (painter, word, width, height);
            }

            public int Height { get; }

            public int Width(string text) => text.Length * width;

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Note(to, $"{word} '{text}' {x},{y} {Color(color)}");
                return Width(text);
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color)
            {
                painter.Note(to, $"{word} '{text}' {x},{y} {Color(color)} cut {width}");
                return text.Length;
            }

            public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                Line(to, text, x + (width - Width(text)) / 2, y + (height - Height) / 2, color);

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }
}
