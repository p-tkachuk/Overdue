using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>
    /// The bug that the player carries, at the pointer: small over the left side and the foot of the bench, and
    /// struggling in his hand over the device. It is bright where he can drop it.
    /// </summary>
    internal sealed class CarriedPainter
    {
        // The hand is from here on to the right, and down to here.
        private const float HAND_LEFT = 431f, HAND_LAST = 367f;

        private const float NO_DROP = 0.4f, NO_DROP_OF_HAND = 0.5f;

        // Of the band that leads to the bug's own place in the box.
        private const int HALF_WIDTH = 3;
        private const float WAY_ALPHA = 80f / 255f;

        private static readonly Vector2 ASIDE = new Vector2(-12f, -12f), MIDDLE_OF_PLACE = new Vector2(16f, 16f);

        private readonly BenchPen pen;
        private readonly IDevices devices;
        private readonly Pointer pointer;
        private readonly HandMotion hand;

        public CarriedPainter(BenchPen pen, IDevices devices, Pointer pointer, HandMotion hand)
        {
            this.pen = pen;
            this.devices = devices;
            this.pointer = pointer;
            this.hand = hand;
        }

        public void Paint(List<Cutout> to, IBench bench)
        {
            if (bench.Carried == null)
            {
                return;
            }

            Bug bug = bench.Carried.Bug;
            Vector4 color = BenchColors.OfKind(bug.Kind);
            var place = new Vector2(MathF.Floor(pointer.Place.X), MathF.Floor(pointer.Place.Y));
            int first = to.Count;
            bool isSmall = place.X < HAND_LEFT || place.Y > HAND_LAST;
            string picture = isSmall ? BenchPictures.USED_BUG : hand.Picture;
            pen.Picture(to, picture, place + ASIDE, isSmall ? BenchColors.BLACK : BenchColors.NEARLY_BLACK);
            if (bench.Entered == null && bench.PointedAt?.Part == BenchPart.Box)
            {
                Vector4 faint = BenchColors.With(color, WAY_ALPHA);
                Band.Add(to, HomeOf(bench) + MIDDLE_OF_PLACE, place, HALF_WIDTH, faint, faint);
            }

            bool canDrop = CanDrop(bench);
            Vector4 bright = isSmall ? color : BenchColors.WHITE;
            float alpha = canDrop ? 1f : isSmall ? NO_DROP : NO_DROP_OF_HAND;
            pen.Picture(to, picture, place + ASIDE, BenchColors.With(bright, alpha));
            Cutout.Free(to, first);
        }

        // The corner of its own place in the box.
        private static Vector2 HomeOf(IBench bench)
        {
            int kind = bench.Carried.Bug.Kind;
            return bench.CornerOf(BenchSpot.InBox(kind, bench.Story.Bugs.Of(kind).IndexOf(bench.Carried)));
        }

        // The seat to which he has come counts before the place at which he points.
        private bool CanDrop(IBench bench)
        {
            Bug bug = bench.Carried.Bug;
            if (bench.Entered is Seat seat)
            {
                return devices.CanPut(bench.Device, seat, bench.Carried) == Seating.Done;
            }

            return bench.PointedAt?.Part switch
            {
                BenchPart.Box => true,
                BenchPart.Leaf => bug.Size < Bug.NODES && bench.Story.Bugs.Petals > 0,
                BenchPart.Bin => bug.Kind != Bug.WILD,
                _ => false,
            };
        }
    }
}
