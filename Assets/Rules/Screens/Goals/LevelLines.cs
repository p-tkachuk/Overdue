using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>
    /// The lines that tell of new levels. Each stands above the one before if that is not old, and fades by the time
    /// that really passes.
    /// </summary>
    internal sealed class LevelLines
    {
        private const string FONT = "messagenarrow";

        private const int LEFT = 200, LOWEST_TOP = 440, STEP = 12;

        // How long a line is seen in its colour, and how long the white one lies over that.
        private const double SECONDS = 8.0, WHITE_SECONDS = 1.0;

        private static readonly Vector3 COLOR = new Vector3(0f, 255f, 102f) / byte.MaxValue;

        private readonly IPainter painter;
        private readonly Clock clock;

        // Those that are still seen, in the order in which they came.
        private readonly List<Line> lines = new List<Line>();

        // The one that came last, also when it is gone; null for none in this story.
        private Line last;

        public LevelLines(IPainter painter, Clock clock)
        {
            this.painter = painter;
            this.clock = clock;
        }

        /// <summary>Takes all away, and the next one stands where the first one does.</summary>
        public void Clear()
        {
            lines.Clear();
            last = null;
        }

        public void Add(string text)
        {
            lines.RemoveAll(line => AgeOf(line) >= SECONDS);
            bool isAbove = last != null && AgeOf(last) < SECONDS;
            last = new Line(text, isAbove ? last.Top - STEP : LOWEST_TOP, clock.RealNow);
            lines.Add(last);
        }

        public void Paint(List<Cutout> to)
        {
            IFont font = painter.Font(FONT);
            if (font == null)
            {
                return;
            }

            foreach (Line line in lines)
            {
                Paint(to, font, line, COLOR, SECONDS);
                Paint(to, font, line, Vector3.One, WHITE_SECONDS);
            }
        }

        private void Paint(List<Cutout> to, IFont font, Line line, Vector3 color, double seconds)
        {
            double left = 1.0 - AgeOf(line) / seconds;
            if (left > 0.0)
            {
                font.Line(to, line.Text, LEFT, line.Top, new Vector4(color, (float)left));
            }
        }

        private double AgeOf(Line line) => clock.RealNow - line.Came;

        private sealed class Line
        {
            /// <param name="came">By <see cref="Clock.RealNow"/>.</param>
            public Line(string text, int top, double came)
            {
                Text = text;
                Top = top;
                Came = came;
            }

            public string Text { get; }

            public int Top { get; }

            public double Came { get; }
        }
    }
}
