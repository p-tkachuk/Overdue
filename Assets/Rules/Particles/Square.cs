using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>
    /// Makes the patches that are squares. The colour is handed on by reference: with two <see cref="Vector4"/> by
    /// value Unity's Mono hands on the wrong four numbers.
    /// </summary>
    internal static class Square
    {
        /// <param name="middle">In the map.</param>
        /// <param name="size">How far it reaches to each side.</param>
        /// <param name="part">The left, upper, right and lower edge of the part of the picture.</param>
        /// <param name="at">What <see cref="Patch.At"/> says.</param>
        public static Patch Make(
            PatchPaint paint, in Vector4 color, Vector3 middle, in Sides sides, float size, Vector4 part,
            Vector3? at) =>
            Make(
                paint, color, middle, sides, size, new Vector2(part.X, part.Y), new Vector2(part.Z, part.Y),
                new Vector2(part.Z, part.W), new Vector2(part.X, part.W), at);

        /// <summary>One whose corners have any places of the picture, from the upper left one round.</summary>
        public static Patch Make(
            PatchPaint paint, in Vector4 color, Vector3 middle, in Sides sides, float size, Vector2 first,
            Vector2 second, Vector2 third, Vector2 fourth, Vector3? at)
        {
            Vector3 right = sides.Right * size;
            Vector3 up = sides.Up * size;
            return new Patch(
                paint, color, new PatchCorner(middle - right + up, first), new PatchCorner(middle + right + up, second),
                new PatchCorner(middle + right - up, third), new PatchCorner(middle - right - up, fourth), at);
        }
    }
}
