using System.Collections.Generic;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>The nodes and the open slots of the device on the bench, and the bugs that sit there.</summary>
    internal sealed class SeatPainter
    {
        private const float USUAL = 0.6f, OUT_OF_REACH = 0.1f;

        // How often the flash is painted over itself.
        private const int FLASHES = 3;

        // From the corner of a seat.
        private static readonly Vector2 PLUG = new Vector2(-2f, 0f), BUG = new Vector2(-2f, -2f);
        private static readonly Vector2 KEYS = new Vector2(-3f, -3f);

        private readonly BenchPen pen;
        private readonly Clock clock;

        public SeatPainter(BenchPen pen, Clock clock)
        {
            this.pen = pen;
            this.clock = clock;
        }

        /// <param name="inside">What is inside the device on the bench.</param>
        public void Paint(List<Cutout> to, IBench bench, Device inside)
        {
            for (int node = 0; node < Bug.NODES; node++)
            {
                Seat seat = Seat.OnNode(node);
                bool isBright = IsBright(bench, seat);
                float alpha = !inside.Reaches(node) ? OUT_OF_REACH : AlphaOf(isBright);
                Vector4 color = BenchColors.With(BenchColors.OfNode(node), alpha);
                PaintSeat(to, bench, seat, inside.OnNode(node), isBright, color);
            }

            for (int column = 0; column < Device.COLUMNS; column++)
            {
                for (int row = 0; row < Device.ROWS; row++)
                {
                    DeviceSlot slot = inside.Slot(row, column);
                    if (slot.IsOpen)
                    {
                        Seat seat = Seat.InSlot(row, column);
                        bool isBright = IsBright(bench, seat);
                        Vector4 color = bench.Watched?.Equals(seat) == true ? BenchColors.LIGHT
                            : BenchColors.With(BenchColors.DARK, AlphaOf(isBright));
                        PaintSeat(to, bench, seat, slot.Bug, isBright, color);
                    }
                }
            }
        }

        private static float AlphaOf(bool isBright) => isBright ? 1f : USUAL;

        private static bool IsBright(IBench bench, Seat seat)
        {
            BenchSpot place = BenchSpot.On(seat);
            return bench.WithKeys?.Equals(place) == true || bench.Entered?.Equals(seat) == true
                || bench.PointedAt?.Equals(place) == true;
        }

        private void PaintSeat(
            List<Cutout> to, IBench bench, Seat seat, Bug? sitting, bool isBright, in Vector4 color)
        {
            BenchSpot place = BenchSpot.On(seat);
            Vector2 corner = bench.CornerOf(place);
            pen.Picture(to, BenchPictures.SEAT, corner, BenchColors.NEARLY_BLACK);
            pen.Picture(to, BenchPictures.PLUG, corner + PLUG, BenchColors.WHITE);
            pen.Picture(to, BenchPictures.SEAT, corner, color);
            if (sitting is Bug bug)
            {
                Vector4 own = BenchColors.With(BenchColors.OfKind(bug.Kind), AlphaOf(isBright));
                pen.Picture(to, BenchPictures.SEATED_BUG, corner + BUG, BenchColors.NEARLY_BLACK);
                pen.Picture(to, BenchPictures.SEATED_BUG, corner + BUG, BugPainter.Now(bench, bug, own));
                if (bench.Filled?.Equals(seat) == true)
                {
                    PaintFlash(to, corner + BUG, clock.RealNow - bench.FilledAt);
                }
            }

            if (bench.WithKeys?.Equals(place) == true)
            {
                pen.Picture(to, BenchPictures.SEAT_WITH_KEYS, corner + KEYS, BenchColors.WHITE);
            }
        }

        // It goes out within a second.
        private void PaintFlash(List<Cutout> to, Vector2 from, double seconds)
        {
            if (seconds >= 1.0)
            {
                return;
            }

            float left = (float)(1.0 - seconds);
            Vector4 color = BenchColors.With(BenchColors.WHITE, left * left);
            for (int time = 0; time < FLASHES; time++)
            {
                pen.Picture(to, BenchPictures.FLASH, from, color);
            }
        }
    }
}
