using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The box of the function that the player watches: the bug in its slot, and what it costs and does.
    /// </summary>
    internal sealed class CurrentFunctionPanel
    {
        private const string UNKNOWN = "???";

        // Of the text for no slot, half a line below its top.
        private const int EMPTY_MIDDLE = 303, EMPTY_TOP = 92;

        private const int HEADING_LEFT = 177, HEADING_TOP = 57, DOTS_LEFT = 212, DOTS_TOP = 59;

        // Where the labels of the two columns end, and the top of the first row.
        private const int LEFT_FIGURES = 235, RIGHT_FIGURES = 350, FIGURES_TOP = 83;

        private static readonly Vector2 FROM = new Vector2(175f, 55f), SIZE = new Vector2(256f, 75f);
        private static readonly Vector2 SLOT = new Vector2(178f, 58f);

        private readonly BenchPen pen;
        private readonly BugPainter looks;
        private readonly IGameTexts texts;
        private readonly IBugs bugs;

        public CurrentFunctionPanel(BenchPen pen, BugPainter looks, IGameTexts texts, IBugs bugs)
        {
            this.pen = pen;
            this.looks = looks;
            this.texts = texts;
            this.bugs = bugs;
        }

        /// <param name="inside">What is inside the device on the bench.</param>
        public void Paint(List<Cutout> to, IBench bench, Device inside)
        {
            pen.Box(to, FROM, SIZE, texts.Text("CurrentFunction"));
            if (bench.Watched is Seat watched)
            {
                PaintSlot(to, bench, inside, inside.Slot(watched.Row, watched.Column));
            }
            else
            {
                pen.WriteAround(
                    to, texts.Text("NoFunctionBugSelected"), EMPTY_MIDDLE, EMPTY_TOP - pen.Height / 2,
                    BenchColors.CYAN);
            }
        }

        private static string Say(int number) => number.ToString(CultureInfo.InvariantCulture);

        private void PaintSlot(List<Cutout> to, IBench bench, Device inside, DeviceSlot slot)
        {
            Bug bug = slot.Bug.Value;
            BugKind kind = bugs.Kinds[bug.Kind];
            int height = pen.Height;
            looks.Heading(to, bench, bug, HEADING_LEFT, HEADING_TOP, false);
            looks.Dots(to, bug, DOTS_LEFT, DOTS_TOP + height, inside);
            pen.Picture(to, BenchPictures.SEAT, SLOT, BenchColors.LIGHT);

            bool isWild = bug.Kind == Bug.WILD;
            string cost = isWild ? UNKNOWN : Say(slot.Cost), output = isWild ? UNKNOWN : Say(slot.Output);
            Vector4 color = BenchColors.OfKind(bug.Kind);
            int second = FIGURES_TOP + height, third = second + height;
            pen.WriteFigure(to, texts.Text("FunctionEffectLabel"), kind.Code, RIGHT_FIGURES, FIGURES_TOP, color);
            pen.WriteFigure(to, texts.Text("FunctionLevelLabel"), Say(bug.Size), LEFT_FIGURES, second, color);
            pen.WriteFigure(to, texts.Text("FunctionCostLabel"), cost, RIGHT_FIGURES, second, color);
            pen.WriteFigure(to, texts.Text("FunctionBugCostLabel"), Say(kind.Output), LEFT_FIGURES, third, color);
            pen.WriteFigure(to, texts.Text("FunctionOutputLabel"), output, RIGHT_FIGURES, third, color);
        }
    }
}
