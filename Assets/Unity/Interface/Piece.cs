using System.Numerics;
using System.Runtime.InteropServices;
using Overdue.Showing;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// A cutout as the graphics card reads it. What it holds, and in which order, is also in Cutout.shader.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct Piece
    {
        private readonly Corner first;
        private readonly Corner second;
        private readonly Corner third;
        private readonly Corner fourth;
        private readonly Vector2 partFrom;
        private readonly Vector2 partTo;
        private readonly float isFree;
        private readonly float sides;

        public Piece(in Cutout cutout)
        {
            first = new Corner(cutout.First);
            second = new Corner(cutout.Second);
            third = new Corner(cutout.Third);
            fourth = new Corner(cutout.Fourth);
            partFrom = cutout.PartFrom;
            partTo = cutout.PartTo;
            isFree = cutout.IsFree ? 1 : 0;
            sides = (float)cutout.Sides;
        }

        [StructLayout(LayoutKind.Sequential)]
        private readonly struct Corner
        {
            private readonly Vector2 place;
            private readonly Vector4 color;

            public Corner(in CutoutCorner corner)
            {
                place = corner.Place;
                color = corner.Color;
            }
        }
    }
}
