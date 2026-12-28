using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>The net between the spots: a beam for each way, and an arrow down to each spot that is free.</summary>
    internal sealed class NetOfWays
    {
        // Half of how wide and high a beam is, and how much longer it is at each end than its way.
        private const float HALF = 1f;

        private const float ALPHA = 0.12f;

        // How much of its colour is at its sides.
        private const float SIDE_SHADE = 0.5f;

        // Its colour goes from green to white and back, by the time in radians. Then it begins so.
        private const double COLOR_START = 4.187743;
        private const double COLOR_MIDDLE = 0.5, COLOR_SWING = 0.5;

        private readonly Clock clock;
        private readonly MarkPieces pieces;
        private readonly MarkShape shape;
        private readonly NetRise rise = new NetRise();

        public NetOfWays(Clock clock, MarkPieces pieces, MarkShape shape)
        {
            this.clock = clock;
            this.pieces = pieces;
            this.shape = shape;
        }

        /// <summary>One frame of a fight, whether the net is seen or not.</summary>
        public void Follow(Battle battle) => rise.Follow(battle);

        public void Add(Battle battle)
        {
            if (rise.Share <= 0f)
            {
                return;
            }

            IList<Spot> spots = battle.Spots;
            for (int at = 0; at < spots.Count; at++)
            {
                AddBeams(spots, at);
                if (battle.At(spots[at]) == null)
                {
                    shape.Add(
                        new Vector4(Vector3.One, rise.Share), spots[at].Place - new Vector3(0f, 0f, rise.Height),
                        Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ);
                }
            }
        }

        // So a way there and back has one beam, and one that only leads back has none.
        private void AddBeams(IList<Spot> spots, int from)
        {
            foreach (Way way in spots[from].Ways)
            {
                int to = PlaceOf(spots, way.To);
                if (to >= from)
                {
                    AddBeam(new MarkWay(spots[from].Place, spots[to].Place));
                }
            }
        }

        /// <summary>Where the spot of a number stands among all; below 0 when there is none.</summary>
        private static int PlaceOf(IList<Spot> spots, int number)
        {
            for (int at = 0; at < spots.Count; at++)
            {
                if (spots[at].Block.Number == number)
                {
                    return at;
                }
            }

            return -1;
        }

        private void AddBeam(MarkWay way)
        {
            Vector3 up = Vector3.UnitZ * HALF;
            Vector3 left = way.Left * HALF;
            Vector3 from = way.From + new Vector3(0f, 0f, rise.Height) - way.Ahead * HALF;
            Vector3 to = from + way.Ahead * (way.Length + HALF + HALF);

            double time = MarkAngles.TimeOf(clock.Now);
            var other = (float)(COLOR_MIDDLE - COLOR_SWING * Math.Cos(time + COLOR_START));
            var color = new Vector3(other, 1f, other);
            var ofSides = new Vector4(color * SIDE_SHADE, ALPHA * rise.Share);
            pieces.Add(ofSides, from - left - up, to - left - up, to - left + up, from - left + up);
            pieces.Add(ofSides, to + left - up, from + left - up, from + left + up, to + left + up);
            pieces.Add(
                new Vector4(color, ALPHA * rise.Share), from - left + up, to - left + up, to + left + up,
                from + left + up);
        }
    }
}
