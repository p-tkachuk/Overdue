using System.Linq;
using System.Numerics;
using Overdue.Chance;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The panels with made-up fonts and pictures. All fonts have the height 9 but "_anox6", which has 6. A letter of
    /// "_anox10" goes 6 on, one of "_anoxthin" 5, of "_anox6" 4, of "_main12" 7 and of "prochars2" 8.
    /// </summary>
    internal sealed class PanelStage
    {
        private const string FOLDER = "graphics/interface/fatstat/";

        /// <summary>The upper left corner of the bar that <see cref="Paint"/> paints.</summary>
        private static readonly Vector2 PLACE = new Vector2(200f, 100f);

        public PanelStage()
        {
            AddFonts(Shelf);
            foreach (string name in new[] { "fs_border", "fs_borderhi", "fs_borderthk", "fs_borderthkhi", "borders" })
            {
                Shelf.Add(FOLDER + name + (name == "borders" ? ".bmp" : ".tga"), 64, 64);
            }

            foreach (string name in new[]
            {
                "proc_group1.atd", "proc_group2.atd", "proc_group3.atd", "fs_procgroup_still.tga", "fs_alphasquare.tga",
                "fs_stat_up.tga", "fs_stat_down.tga",
            })
            {
                Shelf.Add(FOLDER + name, 10, 11);
            }

            Shelf.Add("textures/joey/proc_whitenoise.atd", 32, 32);
            Painter = PaintingUnderTest.Painter(Shelf, new Dice(1));
            Panels = PaintingUnderTest.Panels(Painter, Clock);
        }

        public PictureShelf Shelf { get; } = new PictureShelf();

        public Clock Clock { get; } = new Clock();

        public IPainter Painter { get; }

        public IPanels Panels { get; }

        public static void AddFonts(PictureShelf shelf)
        {
            shelf.AddFont("_anox10", 5, 9);
            shelf.AddFont("_anoxthin", 4, 9);
            shelf.AddFont("_anox6", 3, 6);
            shelf.AddFont("_main12", 6, 9);
            shelf.AddFont("prochars2", 7, 9);
        }

        /// <summary>A bar without a frame, of 100, whose value has not changed.</summary>
        public static FigureBar Bar(float value) =>
            new FigureBar { Value = value, Before = value, Most = 100f, HasFrame = false };

        /// <summary>Paints a bar at 200, 100.</summary>
        public Painted Paint(FigureBar bar)
        {
            Painted painted = New();
            Panels.Bar(painted.Cutouts, PLACE, bar);
            return painted;
        }

        public Painted New() => new Painted(Shelf);

        /// <summary>
        /// The shaded rectangles from the back to the front, as their left and right sides, their tops and ends, counted
        /// from the corner of the bar, and the red, green and blue at their tops and ends:
        /// "0-45 0-4: 48 0 0 > 255 0 0".
        /// </summary>
        public static string[] Shades(Painted painted) => painted.Cutouts.Where(one => one.Picture == null)
            .Select(one => $"{Painted.Number(one.First.Place.X - PLACE.X)}-{Painted.Number(one.Third.Place.X - PLACE.X)} "
                + $"{Painted.Number(one.First.Place.Y - PLACE.Y)}-{Painted.Number(one.Third.Place.Y - PLACE.Y)}: "
                + $"{Rgb(one.First)} > {Rgb(one.Fourth)}").ToArray();

        /// <summary>
        /// Only where something is filled or marked and in which colour at its top, one for each place:
        /// "0-45: 48 0 0".
        /// </summary>
        public static string[] Tops(Painted painted) => Shades(painted).Where(one => one.Contains(" 0-4: "))
            .Select(one => one.Replace(" 0-4", string.Empty)).Select(one => one.Substring(0, one.IndexOf(" >")))
            .ToArray();

        /// <summary>The colour of the first letter, with red, green, blue and alpha up to 255.</summary>
        public static string TextColor(Painted painted, char letter) => Painted.ColorOf(painted.Letter(letter).First);

        private static string Rgb(CutoutCorner corner)
        {
            string color = Painted.ColorOf(corner);
            return color.Substring(0, color.LastIndexOf(' '));
        }
    }
}
