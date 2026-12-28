using System.Numerics;
using Overdue.Pictures;

namespace Overdue.Showing
{
    /// <summary>
    /// A flat piece that floats in the level, such as a puff of smoke, a spark or a part of a beam: a four-cornered
    /// part of a picture in one colour. It is seen from both sides. No light falls on it, but fog lies over it if
    /// its paint does not say otherwise.
    /// </summary>
    public readonly struct Patch
    {
        /// <param name="color">
        /// Red, green, blue and alpha, from 0 to 1: what the colours and the alpha of the picture are multiplied by.
        /// </param>
        /// <param name="first">The others follow round. It is drawn as two triangles: 1, 2, 3 and 1, 3, 4.</param>
        /// <param name="at">What <see cref="At"/> says.</param>
        public Patch(
            PatchPaint paint, Vector4 color, PatchCorner first, PatchCorner second, PatchCorner third,
            PatchCorner fourth, Vector3? at)
        {
            Paint = paint;
            Color = color;
            First = first;
            Second = second;
            Third = third;
            Fourth = fourth;
            At = at;
        }

        public PatchPaint Paint { get; }

        public Vector4 Color { get; }

        public PatchCorner First { get; }

        public PatchCorner Second { get; }

        public PatchCorner Third { get; }

        public PatchCorner Fourth { get; }

        /// <summary>
        /// Where in the map it counts as being when all that is seen through is sorted, the farthest first: the glass
        /// of the map, people who are seen through, and patches. A patch comes after a person or a thing that is as far.
        /// Null for one that is drawn right after the walls and the sky: doors, people and things come later, and
        /// cover it even when they stand behind it.
        /// </summary>
        public Vector3? At { get; }
    }

    /// <summary>A corner of a <see cref="Patch"/>.</summary>
    public readonly struct PatchCorner
    {
        /// <param name="place">In the map.</param>
        /// <param name="part">
        /// Where in the picture it is, from its upper left corner to the right and down: 1 is as wide or as high as the
        /// picture. Beyond 0 and 1 there is what <see cref="PatchPaint.IsRepeated"/> says.
        /// </param>
        /// <param name="alpha">
        /// How much of the alpha of the patch there is, from 0 to 1. It goes over evenly from corner to corner.
        /// </param>
        public PatchCorner(Vector3 place, Vector2 part, float alpha = 1f)
        {
            Place = place;
            Part = part;
            Alpha = alpha;
        }

        public Vector3 Place { get; }

        public Vector2 Part { get; }

        public float Alpha { get; }
    }

    /// <summary>
    /// What patches are drawn with. It never changes. Patches that are alike have the same object, so that they can be
    /// drawn at once.
    /// </summary>
    public sealed class PatchPaint
    {
        /// <param name="picture">Null for the colour alone.</param>
        /// <param name="isRepeated">
        /// Whether the picture repeats beyond its edges, and is seen from afar by smaller copies of it, as the pictures
        /// of walls are. If not, the pixels at its edges go on, and it is the same from everywhere.
        /// </param>
        /// <param name="isInFog">What <see cref="IsInFog"/> says.</param>
        public PatchPaint(
            Picture picture, PatchBlend blend = PatchBlend.Adds, PatchDepth depth = PatchDepth.Before,
            bool isRepeated = false, bool isInFog = true)
        {
            Picture = picture;
            Blend = blend;
            Depth = depth;
            IsRepeated = isRepeated;
            IsInFog = isInFog;
        }

        public Picture Picture { get; }

        public PatchBlend Blend { get; }

        public PatchDepth Depth { get; }

        public bool IsRepeated { get; }

        /// <summary>
        /// Whether the fog that is everywhere lies over it. If not, it has its own colour however far away it is, as
        /// what marks something for the player.
        /// </summary>
        public bool IsInFog { get; }
    }

    /// <summary>How the colour of a patch goes together with what is behind it.</summary>
    public enum PatchBlend
    {
        /// <summary>It is added, as much of it as its alpha says, so that the picture only gets brighter.</summary>
        Adds,

        /// <summary>It covers what is behind it, as much as its alpha says.</summary>
        Mixes,
    }

    /// <summary>
    /// Where a patch is seen, by what stands in the level. It hides nothing itself, whatever comes after it.
    /// </summary>
    public enum PatchDepth
    {
        /// <summary>Where nothing is nearer to the eye. What is just as near does not hide it.</summary>
        Before,

        /// <summary>Only where something is nearer.</summary>
        Behind,

        /// <summary>Everywhere.</summary>
        Always,

        /// <summary>Only where all else is farther from the eye: what is just as near hides it.</summary>
        InFront,
    }
}
