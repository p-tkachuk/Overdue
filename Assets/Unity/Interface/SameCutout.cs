using System.Numerics;
using Overdue.Showing;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// Says whether two cutouts look alike, whatever the pixels of a picture that moves are now. It is asked for each
    /// in every frame, so it goes by the single numbers, which is the fastest.
    /// </summary>
    internal static class SameCutout
    {
        public static bool Is(in Cutout one, in Cutout other) =>
            ReferenceEquals(one.Picture, other.Picture)
            && ReferenceEquals(one.Played, other.Played)
            && one.IsFree == other.IsFree
            && one.Sides == other.Sides
            && Is(one.PartFrom, other.PartFrom)
            && Is(one.PartTo, other.PartTo)
            && Is(one.First, other.First)
            && Is(one.Second, other.Second)
            && Is(one.Third, other.Third)
            && Is(one.Fourth, other.Fourth);

        private static bool Is(in CutoutCorner one, in CutoutCorner other) =>
            Is(one.Place, other.Place) && Is(one.Color, other.Color);

        private static bool Is(in Vector2 one, in Vector2 other) => one.X == other.X && one.Y == other.Y;

        private static bool Is(in Vector4 one, in Vector4 other) =>
            one.X == other.X && one.Y == other.Y && one.Z == other.Z && one.W == other.W;
    }
}
