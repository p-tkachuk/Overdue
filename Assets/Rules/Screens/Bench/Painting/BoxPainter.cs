using System.Collections.Generic;
using System.Numerics;
using Overdue.Mystech;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The bugs in the places of the box.</summary>
    internal sealed class BoxPainter
    {
        // The kinds from 0 on that have a row in the box. The wild one has the last row.
        private const int USUAL_KINDS = 8;

        private const float FREE = 0.85f, USED = 0.4f;

        private static readonly Vector2 INSET = new Vector2(4f, 4f);

        private readonly BenchPen pen;
        private readonly BugPainter looks;
        private readonly IDevices devices;

        public BoxPainter(BenchPen pen, BugPainter looks, IDevices devices)
        {
            this.pen = pen;
            this.looks = looks;
            this.devices = devices;
        }

        public void Paint(List<Cutout> to, IBench bench)
        {
            for (int number = 0; number < BugBox.PLACES; number++)
            {
                for (int kind = 0; kind < USUAL_KINDS; kind++)
                {
                    PaintPlace(to, bench, kind, number);
                }

                PaintPlace(to, bench, Bug.WILD, number);
            }
        }

        private void PaintPlace(List<Cutout> to, IBench bench, int kind, int number)
        {
            IList<BoxedBug> row = bench.Story.Bugs.Of(kind);
            if (number >= row.Count)
            {
                return;
            }

            BoxedBug boxed = row[number];
            BenchSpot place = BenchSpot.InBox(kind, number);
            bool isMarked = BugPainter.IsChosen(bench, boxed.Bug) || bench.WithKeys?.Equals(place) == true;
            bool isUsed = IsUsed(bench, boxed);
            string picture = isUsed ? BenchPictures.USED_BUG : BenchPictures.FREE_BUG;
            bool isBright = isMarked || bench.PointedAt?.Equals(place) == true;
            float alpha = isBright ? 1f : isUsed ? USED : FREE;
            Vector4 color = BenchColors.With(BenchColors.OfKind(kind), alpha);
            Vector2 corner = bench.CornerOf(place), from = corner + INSET;

            pen.Picture(to, BenchPictures.FREE_BUG, from, BenchColors.BLACK);
            pen.Picture(to, picture, from, BugPainter.Now(bench, boxed.Bug, color));
            if (!isUsed)
            {
                looks.Lines(to, boxed.Bug, from);
            }

            if (isMarked)
            {
                looks.Frame(to, bench, boxed.Bug, corner);
            }
        }

        // A bug can have the number of a device that the party does not have any more. Then it is free.
        private bool IsUsed(IBench bench, BoxedBug boxed) =>
            boxed == bench.Carried
            || (boxed.Device != 0 && devices.HolderOf(bench.Story.Party, boxed) != null);
    }
}
