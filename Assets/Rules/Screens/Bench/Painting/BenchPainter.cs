using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// Paints the bench for MysTech devices, but for its controls. What goes by time moves on in
    /// <see cref="PaintUnder"/>, so that it stands still while another page is shown.
    /// </summary>
    public sealed class BenchPainter : IBenchPainter
    {
        private const string PETALS_FONT = "anox5";

        private const int PETALS_MIDDLE = 53, PETALS_TOP = 282;

        private static readonly Vector2 UPPER_BACK = new Vector2(440f, 5f), LOWER_BACK = new Vector2(440f, 205f);
        private static readonly Vector2 BACK_SIZE = new Vector2(200f, 200f);
        private static readonly Vector4 BACK_COLOR = new Vector4(1f, 1f, 1f, 0.9f);
        private static readonly Vector2 BOX = new Vector2(175f, 160f), BOX_SIZE = new Vector2(256f, 288f);
        private static readonly Vector2 FOOT = new Vector2(2f, 395f);

        private readonly IPainter painter;
        private readonly IPanels panels;
        private readonly IGameTexts texts;
        private readonly IDevices devices;
        private readonly BenchPen pen;
        private readonly LineGlow glow;
        private readonly HandMotion hand;
        private readonly DevicePanel device;
        private readonly CurrentBugPanel currentBug;
        private readonly CurrentFunctionPanel currentFunction;
        private readonly BoxPainter box;
        private readonly NodeLines nodeLines;
        private readonly SeatPainter seats;
        private readonly CarriedPainter carried;

        /// <param name="board">
        /// Where the controls of the menus are. The only <see cref="EditField"/> on it, while the bench is shown, is
        /// the field for a device's name.
        /// </param>
        public BenchPainter(
            IPainter painter, IPanels panels, IControlBoard board, IGameTexts texts, IDevices devices, IBugs bugs,
            ISpells spells, IThings things, Pointer pointer, Clock clock, Dice dice)
        {
            this.painter = painter;
            this.panels = panels;
            this.texts = texts;
            this.devices = devices;
            pen = new BenchPen(painter, panels);
            glow = new LineGlow(clock);
            hand = new HandMotion(clock, dice);
            var order = new LineOrder(bugs);
            var looks = new BugPainter(pen, bugs, order);
            device = new DevicePanel(pen, painter, panels, board, texts, spells);
            currentBug = new CurrentBugPanel(pen, looks, texts, devices, bugs, things);
            currentFunction = new CurrentFunctionPanel(pen, looks, texts, bugs);
            box = new BoxPainter(pen, looks, devices);
            nodeLines = new NodeLines(order, glow);
            seats = new SeatPainter(pen, clock);
            carried = new CarriedPainter(pen, devices, pointer, hand);
        }

        public void PaintUnder(List<Cutout> to, IBench bench)
        {
            glow.Frame(bench.OpenedAt);
            hand.Frame();
            Device inside = devices.Look(bench.Device);
            painter.Picture(to, BenchPictures.UPPER_BACK, UPPER_BACK, BACK_SIZE, BACK_COLOR);
            painter.Picture(to, BenchPictures.LOWER_BACK, LOWER_BACK, BACK_SIZE, BACK_COLOR);
            device.Paint(to, inside);
            panels.Panel(to, BOX, BOX_SIZE, texts.Text("AvailableBugs"));
            currentBug.Paint(to, bench, inside);
            currentFunction.Paint(to, bench, inside);
        }

        public void PaintOver(List<Cutout> to, IBench bench)
        {
            Device inside = devices.Look(bench.Device);
            box.Paint(to, bench);
            nodeLines.Paint(to, bench, inside);
            seats.Paint(to, bench, inside);
            pen.Picture(to, BenchPictures.FOOT, FOOT, BenchColors.WHITE);
            string petals = bench.Story.Bugs.Petals.ToString(CultureInfo.InvariantCulture);
            pen.WriteAround(to, petals, PETALS_MIDDLE, PETALS_TOP, BenchColors.WHITE, PETALS_FONT);
            carried.Paint(to, bench);
        }
    }
}
