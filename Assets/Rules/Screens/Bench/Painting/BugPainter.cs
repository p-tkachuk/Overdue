using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>How a bug looks: its heading, its lines, its frame and its dots, and when it is faint.</summary>
    internal sealed class BugPainter
    {
        private const float FAINT = 0.6f;

        // Of a heading, from its corner on.
        private const int INSET = 3, NAME_LEFT = 35;

        private const int DOT_STEP = 12;

        // As many as there are pictures of lines.
        private const int LINES = 12;

        private readonly BenchPen pen;
        private readonly IBugs bugs;
        private readonly LineOrder order;
        private readonly string[] linePictures = Enumerable.Range(0, LINES).Select(BenchPictures.OfLine).ToArray();

        public BugPainter(BenchPen pen, IBugs bugs, LineOrder order)
        {
            this.pen = pen;
            this.bugs = bugs;
            this.order = order;
        }

        public static bool IsChosen(IBench bench, Bug bug) => bench.Chosen?.Bug.Equals(bug) == true;

        /// <summary>The colour of something of a bug that gets faint with it, as it is now.</summary>
        /// <param name="color">What it is while the bug is not faint.</param>
        public static Vector4 Now(IBench bench, Bug bug, in Vector4 color) =>
            bench.IsFaint && IsChosen(bench, bug) ? BenchColors.With(color, color.W * FAINT) : color;

        /// <summary>Adds the bug as it is in the box, and its name beside it.</summary>
        public void Heading(List<Cutout> to, IBench bench, Bug bug, int x, int y, bool hasFrame)
        {
            Vector4 color = BenchColors.OfKind(bug.Kind);
            var from = new Vector2(x, y);
            Vector2 inside = from + new Vector2(INSET);
            pen.Picture(to, BenchPictures.FREE_BUG, inside, Now(bench, bug, color));
            Lines(to, bug, inside);
            if (hasFrame)
            {
                Frame(to, bench, bug, from - Vector2.One);
            }

            pen.Write(to, bugs.Kinds[bug.Kind].Name, x + NAME_LEFT, y, color);
        }

        /// <summary>Adds the lines between its nodes, small.</summary>
        public void Lines(List<Cutout> to, Bug bug, Vector2 from)
        {
            foreach (BugLine line in order.Of(bug))
            {
                pen.Picture(to, linePictures[line.Number], from, BenchColors.GREY);
            }
        }

        public void Frame(List<Cutout> to, IBench bench, Bug bug, Vector2 from) =>
            pen.Picture(to, BenchPictures.FRAME, from, Now(bench, bug, BenchColors.WHITE));

        /// <summary>Adds a dot for each node that it covers.</summary>
        /// <param name="inside">
        /// The device whose bugs on these nodes are shown under the dots; null for none.
        /// </param>
        public void Dots(List<Cutout> to, Bug bug, int x, int y, Device inside = null)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                if (!bug.Covers(node))
                {
                    continue;
                }

                var from = new Vector2(x, y);
                if (inside?.OnNode(node) is Bug feeding)
                {
                    pen.Picture(to, BenchPictures.FILLED_DOT, from, BenchColors.OfKind(feeding.Kind));
                }

                pen.Picture(to, BenchPictures.DOT, from, BenchColors.OfNode(node));
                x += DOT_STEP;
            }
        }
    }
}
