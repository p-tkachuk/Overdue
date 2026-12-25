using System;
using System.Numerics;
using Overdue.Collision;

namespace Overdue.Leading
{
    /// <summary>
    /// Where he comes free of something that he is in. It is looked for from the outside: from a place that is free
    /// back to where he is, until he is up against it.
    /// </summary>
    internal sealed class WayOut
    {
        // How far up and how far aside he can come free, with a little for the space that is left between him and it.
        private const float HIGHEST = 32.1f;
        private const float WIDEST = 40f;

        // Into how many ways a full circle is cut.
        private const int WAYS = 16;

        private readonly Room room;

        public WayOut(Room room)
        {
            this.room = room;
        }

        /// <param name="way">Which way he pushes: of the sides, the one nearest to it is taken.</param>
        /// <param name="free">Where he is free; where he was if there is no such place.</param>
        public bool TryFind(Vector3 place, Vector3 way, out Vector3 free)
        {
            if (TryFrom(place, new Vector3(0f, 0f, HIGHEST), out free))
            {
                return true;
            }

            for (int index = 0; index < WAYS; index++)
            {
                // Straight on first, then to the left and to the right, always further away from it.
                int aside = (index + 1) / 2 * (index % 2 == 0 ? 1 : -1);
                Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, aside * 2f * MathF.PI / WAYS);
                if (TryFrom(place, Vector3.Transform(way, turn) * WIDEST, out free))
                {
                    return true;
                }
            }

            free = place;
            return false;
        }

        private bool TryFrom(Vector3 place, Vector3 off, out Vector3 free)
        {
            // What he is in does not stop him on the way out, and anything else does.
            Meeting there = room.Move(place, place + off);
            Meeting back = there.StaysInside ? there : room.Move(there.Place, place);
            free = back.Place;
            return !there.StaysInside && !back.BeginsInside;
        }
    }
}
