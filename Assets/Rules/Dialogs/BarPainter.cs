using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Dialogs
{
    /// <summary>Paints bars of progress.</summary>
    internal sealed class BarPainter
    {
        private const int WHOLE = 100;
        private const string SIGN = "%";

        // What the text takes up for its place in the middle, whatever its font.
        private const int HALF_OF_LETTER = 4;
        private const int HEIGHT_OF_TEXT = 8;

        private static readonly Vector4 FILLED = ControlColors.Of(0, 112, 127, 191);

        private readonly IPainter painter;

        public BarPainter(IPainter painter)
        {
            this.painter = painter;
        }

        public void Paint(List<Cutout> to, ProgressBar bar)
        {
            ControlFrame.Paint(to, bar, bar.Height);
            int filled = (int)((long)bar.Width * bar.Percent / WHOLE);
            if (filled > 0 && bar.Height > 0)
            {
                var from = new Vector2(bar.X, bar.Y);
                to.Add(new Cutout(from, from + new Vector2(filled, bar.Height), FILLED));
            }

            string share = bar.Percent.ToString(CultureInfo.InvariantCulture) + SIGN;
            painter.Font(bar.Font)?.Line(
                to, share, bar.X + bar.Width / 2 - HALF_OF_LETTER * share.Length,
                bar.Y + (bar.Height - HEIGHT_OF_TEXT) / 2, ControlColors.PLAIN);
        }
    }
}
