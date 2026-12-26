using System.Linq;
using System.Numerics;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>Patches and paints for tests. If nothing else is said, a patch fills the view.</summary>
    internal static class MadeUpPatches
    {
        /// <summary>The corners of a whole picture, from the upper left one round to the right.</summary>
        public static readonly Vector2[] WHOLE =
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
        };

        /// <summary>One colour, without a picture.</summary>
        public static PatchPaint Bare(PatchBlend blend, PatchDepth depth = PatchDepth.Before) =>
            new PatchPaint(null, blend, depth);

        /// <summary>One colour, which is seen half through.</summary>
        public static PatchPaint Glass(byte red, byte green, byte blue) => new PatchPaint(
            MadeUpPictures.Plain(new Color32(red, green, blue, 128)), PatchBlend.Mixes);

        /// <summary>A patch that shows its paint as it is, or in a colour of its own.</summary>
        /// <param name="corners">As <see cref="DrawnLevel.Wall"/> gives them.</param>
        /// <param name="at">Where it counts as being; null for before the things.</param>
        /// <param name="part">Of the picture, for each corner; null for the whole.</param>
        public static Patch Of(
            PatchPaint paint, Vector3[] corners, Vector3? at, Vector4? color = null, Vector2[] part = null,
            float[] alphas = null)
        {
            PatchCorner[] made = corners.Select((place, corner) => new PatchCorner(
                place, (part ?? WHOLE)[corner], alphas?[corner] ?? 1f)).ToArray();
            return new Patch(paint, color ?? Vector4.One, made[0], made[1], made[2], made[3], at);
        }

        /// <summary>One that fills the view, and counts as being where it is.</summary>
        public static Patch Across(PatchPaint paint, float distance, Vector4? color = null) =>
            Of(paint, DrawnLevel.Wall(distance), new Vector3(distance, 0, 0), color);
    }
}
