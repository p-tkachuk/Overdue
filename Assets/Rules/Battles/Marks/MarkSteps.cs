using System.Numerics;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// What shows where somebody is to step: arrows that wander from his spot to the other one, and a ring there.
    /// </summary>
    internal sealed class MarkSteps
    {
        private const int ARROWS = 6;

        // Which part of its way an arrow would go in a second if it was as fast everywhere.
        private const double SPEED = 0.5;

        // How many degrees it has been turned at the end of the way, for each second of the time.
        private const double TURN = -0.54;

        private const double QUARTER_TURN = 90.0, HALF_TURN = 180.0;
        private const float ARROW_SIZE = 0.6f;

        private const float RING_ALPHA = 0.8f;
        private const float RING_HEIGHT = 5f;

        // How wide its box is, for each unit that it is away from the eye.
        private const float RING_WIDTH = 0.12f;

        private static readonly Vector3 COLOR = new Vector3(0f, 1f, 0f);

        private readonly Clock clock;
        private readonly MarkPieces pieces;
        private readonly MarkWalls walls;
        private readonly MarkShape shape;

        public MarkSteps(Clock clock, MarkPieces pieces, MarkWalls walls, MarkShape shape)
        {
            this.clock = clock;
            this.pieces = pieces;
            this.walls = walls;
            this.shape = shape;
        }

        public void Add(Spot from, Spot to)
        {
            var way = new MarkWay(from.Place, to.Place);
            for (int arrow = 0; arrow < ARROWS; arrow++)
            {
                AddArrow(way, arrow);
            }

            Vector3 middle = to.Place + new Vector3(0f, 0f, RING_HEIGHT);
            float width = RING_WIDTH * Vector3.Distance(middle, pieces.Eye);
            var half = new Vector3(width / 2f, width / 2f, 0f);
            walls.AddRing(new MarkBox(middle - half, middle + half), new Vector4(COLOR, RING_ALPHA));
        }

        private void AddArrow(MarkWay way, int number)
        {
            double time = MarkAngles.TimeOf(clock.Now);
            double part = ((double)number / ARROWS + time * SPEED) % 1.0;
            double share = MarkAngles.Sine(QUARTER_TURN * MarkAngles.Sine(QUARTER_TURN * part));
            double turn = TURN * time * share;
            var cosine = (float)MarkAngles.Cosine(turn);
            var sine = (float)MarkAngles.Sine(turn);
            shape.Add(
                new Vector4(COLOR, (float)MarkAngles.Sine(HALF_TURN * share)),
                way.From + way.Ahead * (float)(share * way.Length),
                (Vector3.UnitZ * cosine + way.Left * sine) * ARROW_SIZE,
                (way.Left * cosine - Vector3.UnitZ * sine) * ARROW_SIZE,
                way.Ahead * -ARROW_SIZE);
        }
    }
}
