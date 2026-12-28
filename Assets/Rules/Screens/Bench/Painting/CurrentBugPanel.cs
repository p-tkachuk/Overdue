using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The box of the chosen bug: what it is, in which device it sits, and what it does there or would do where the
    /// player has come with it.
    /// </summary>
    internal sealed class CurrentBugPanel
    {
        private const string DEVICE_FONT = "thinbright";
        private const string UNKNOWN = "???", REFUSED = "XXX", NOTHING = "0";

        // Of the text for no bug, half a line below its top.
        private const int EMPTY_MIDDLE = 85, EMPTY_TOP = 335;

        private const int HEADING_LEFT = 10, HEADING_TOP = 305, DOTS_LEFT = 45, DOTS_TOP = 307;
        private const int DEVICE_RIGHT = 160, DEVICE_TOP = 390;

        private const int FUNCTION_LEFT = 10, FUNCTION_TOP = 342, CODE_LEFT = 55, CODE_TOP = 352;

        private const int SHARE_MIDDLE = 29, SHARE_TOP = 375, FIGURES_RIGHT = 125, FIGURES_TOP = 341;
        private const float HUNDREDTHS = 100f;

        private static readonly Vector2 FROM = new Vector2(5f, 270f), SIZE = new Vector2(160f, 130f);
        private static readonly Vector2 SLOT = new Vector2(10f, 364f), BUG_IN_SLOT = new Vector2(20f, 360f);
        private static readonly Vector2 NODE = new Vector2(10f, 349f), BUG_ON_NODE = new Vector2(20f, 345f);

        private readonly BenchPen pen;
        private readonly BugPainter looks;
        private readonly IGameTexts texts;
        private readonly IDevices devices;
        private readonly IBugs bugs;
        private readonly IThings things;

        public CurrentBugPanel(
            BenchPen pen, BugPainter looks, IGameTexts texts, IDevices devices, IBugs bugs, IThings things)
        {
            this.pen = pen;
            this.looks = looks;
            this.texts = texts;
            this.devices = devices;
            this.bugs = bugs;
            this.things = things;
        }

        /// <param name="inside">What is inside the device on the bench.</param>
        public void Paint(List<Cutout> to, IBench bench, Device inside)
        {
            pen.Box(to, FROM, SIZE, texts.Text("CurrentBug"));
            BoxedBug chosen = bench.Chosen;
            if (chosen == null)
            {
                pen.WriteAround(
                    to, texts.Text("NoInfoBugSelected"), EMPTY_MIDDLE, EMPTY_TOP - pen.Height / 2, BenchColors.CYAN);
                return;
            }

            looks.Heading(to, bench, chosen.Bug, HEADING_LEFT, HEADING_TOP, true);
            looks.Dots(to, chosen.Bug, DOTS_LEFT, DOTS_TOP + pen.Height);
            Thing holder = chosen.Device == 0 ? null : devices.HolderOf(bench.Story.Party, chosen);
            string place = holder == null ? texts.Text("Unassigned") : things.ShownName(holder);
            pen.WriteUpTo(to, place, DEVICE_RIGHT, DEVICE_TOP, BenchColors.WHITE, DEVICE_FONT);

            bool isHere = holder == bench.Device;
            Seat? own = holder == null ? null : SeatOf(isHere ? inside : devices.Look(holder), chosen.Bug);
            Seat? target = bench.Entered ?? (isHere ? own : null);
            if (own?.IsNode == false || target?.IsNode == false)
            {
                PaintFunction(to, chosen.Bug);
            }
            else
            {
                PaintFeeding(to, bench, target?.Node);
            }
        }

        private static Seat? SeatOf(Device inside, Bug bug)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                if (inside.OnNode(node)?.Equals(bug) == true)
                {
                    return Seat.OnNode(node);
                }
            }

            for (int row = 0; row < Device.ROWS; row++)
            {
                for (int column = 0; column < Device.COLUMNS; column++)
                {
                    if (inside.Slot(row, column).Bug?.Equals(bug) == true)
                    {
                        return Seat.InSlot(row, column);
                    }
                }
            }

            return null;
        }

        private static string Say(int number) => number.ToString(CultureInfo.InvariantCulture);

        // In a slot it says what a row of the device does.
        private void PaintFunction(List<Cutout> to, Bug bug)
        {
            Vector4 color = BenchColors.OfKind(bug.Kind);
            pen.Picture(to, BenchPictures.SEAT, SLOT, BenchColors.DARK);
            pen.Picture(to, BenchPictures.USED_BUG, BUG_IN_SLOT, color);
            pen.Write(to, texts.Text("CreateFunction"), FUNCTION_LEFT, FUNCTION_TOP, BenchColors.CYAN);
            pen.Write(to, bugs.Kinds[bug.Kind].Code, CODE_LEFT, CODE_TOP + pen.Height, color);
        }

        // On a node it makes rows stronger.
        private void PaintFeeding(List<Cutout> to, IBench bench, int? node)
        {
            Bug bug = bench.Chosen.Bug;
            Vector4 color = BenchColors.OfKind(bug.Kind);
            Vector4 seat = node is int number ? BenchColors.OfNode(number) : BenchColors.NO_SEAT;
            pen.Picture(to, BenchPictures.SEAT, NODE, seat);
            pen.Picture(to, BenchPictures.USED_BUG, BUG_ON_NODE, color);

            bool isWild = bug.Kind == Bug.WILD;
            (string share, string output) = node is int fed && !isWild ? Feed(bench, fed) : (UNKNOWN, UNKNOWN);
            int height = pen.Height;
            pen.WriteAround(to, share, SHARE_MIDDLE, SHARE_TOP + height / 2, BenchColors.CYAN);
            string size = isWild ? UNKNOWN : Say(bug.Size), cost = isWild ? UNKNOWN : Say(bugs.Kinds[bug.Kind].Output);
            pen.WriteFigure(to, texts.Text("BugLevelLabel"), size, FIGURES_RIGHT, FIGURES_TOP, color);
            pen.WriteFigure(to, texts.Text("BugCostLabel"), cost, FIGURES_RIGHT, FIGURES_TOP + height, color);
            pen.WriteFigure(to, texts.Text("BugOutputLabel"), output, FIGURES_RIGHT, FIGURES_TOP + 2 * height, color);
        }

        // What the node makes of the bug there, and what it puts out then.
        private (string Share, string Output) Feed(IBench bench, int node)
        {
            Bug bug = bench.Chosen.Bug;
            if (devices.CanPut(bench.Device, Seat.OnNode(node), bench.Chosen) != Seating.Done)
            {
                return (REFUSED, NOTHING);
            }

            return ($"+{Say((int)(bugs.Multiplier(bug, node) * HUNDREDTHS))}%", Say(bugs.Output(bug, node)));
        }
    }
}
