using System.Numerics;
using Overdue.Collision;

namespace Overdue.Walks
{
    /// <summary>Finds the floors under a net, and whether one can stand on them.</summary>
    internal sealed class NetFloor
    {
        // The box that is let down in each cell is so high, and as wide as the cell; both less a hair.
        private const float HEIGHT = 64f;

        // It is let down to so far under the net.
        private const float UNDER = 18f;

        // From each corner of its foot the ground may be so far down, for so long a cell.
        private const float DEEPEST = 18f;
        private const float FOR_CELL = 32f;
        private const int CORNERS = 4;

        // What faces up as much as this is flat enough to stand on.
        private const float FLAT = 0.6f;

        // To look under a floor the box is put so far into it. There are not nearly as many floors above each other.
        private const float INTO = 1f;
        private const int MOST_FLOORS = 64;

        private readonly NetShape shape;
        private readonly ISpace space;
        private readonly Vector3 lowest;
        private readonly Vector3 highest;

        public NetFloor(NetShape shape, ISpace space)
        {
            this.shape = shape;
            this.space = space;
            float half = shape.Cell / 2f * NetShape.A_HAIR_LESS;
            lowest = new Vector3(-half, -half, 0f);
            highest = new Vector3(half, half, HEIGHT * NetShape.A_HAIR_LESS);
        }

        /// <summary>How high the floor is at a place of the net.</summary>
        /// <returns>Whether one can stand there.</returns>
        public bool TryFind(Vector2 middle, out float floor)
        {
            var from = new Vector3(middle, shape.Highest.Z);
            Vector3 place = shape.IsLowest ? Lowest(from) : Drop(from).Place;
            floor = place.Z;
            return HoldsHim(place);
        }

        // Goes on under each floor. Between two floors there may be too little room to stand.
        private Vector3 Lowest(Vector3 from)
        {
            Meeting down = Drop(from);
            Vector3 best = down.Place;
            for (int left = MOST_FLOORS; left > 0 && down.IsStopped; left--)
            {
                if (!space.Move(down.Place, down.Place, lowest, highest, Barriers.FOR_NETS).BeginsInside)
                {
                    best = down.Place;
                }

                down = Drop(down.Place - Vector3.UnitZ * INTO);
            }

            return best;
        }

        // To the first floor under a place, or to the end when there is none.
        private Meeting Drop(Vector3 from)
        {
            var to = new Vector3(from.X, from.Y, shape.Lowest.Z - UNDER);
            return space.Move(from, from.Z > to.Z ? to : from, lowest, highest, Barriers.FOR_NETS);
        }

        // One can stand where at least one corner of the foot is free, and at least one has flat ground under it.
        private bool HoldsHim(Vector3 place)
        {
            bool isFree = false;
            bool hasGround = false;
            Vector3 down = Vector3.UnitZ * (DEEPEST * shape.Cell / FOR_CELL);
            for (int corner = 0; corner < CORNERS && !(isFree && hasGround); corner++)
            {
                Vector3 from = place + new Vector3(
                    (corner & 1) == 0 ? lowest.X : highest.X, (corner & 2) == 0 ? lowest.Y : highest.Y, 0f);
                Meeting line = space.Move(from, from - down, Vector3.Zero, Vector3.Zero, Barriers.FOR_NETS);
                isFree |= !line.BeginsInside;
                hasGround |= line.IsStopped && line.Normal.Z >= FLAT;
            }

            return isFree && hasGround;
        }
    }
}
