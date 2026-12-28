using System.Collections.Generic;
using System.Numerics;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>
    /// The flat pieces of which all marks are made. Each is seen from one side only, so one is added only when the eye
    /// is on that side.
    /// </summary>
    internal sealed class MarkPieces
    {
        private const int SHADE_WIDTH = 2;
        private const byte FULL = 255, HALF = 128;

        // The middles of the two pixels of the shade.
        private static readonly Vector2 AT_RIM = new Vector2(0.25f, 0.5f), AT_MIDDLE = new Vector2(0.75f, 0.5f);

        private readonly PatchPaint plain = MakePaint(null);
        private readonly PatchPaint shaded = MakePaint(MakeShade());

        private List<Patch> patches;

        /// <summary>Where all of this frame is seen from.</summary>
        public Vector3 Eye { get; private set; }

        /// <summary>A frame begins. Its pieces lie over each other in the order in which they are added.</summary>
        public void Begin(Shown shown)
        {
            patches = shown.Patches;
            Eye = shown.Eye.Place;
        }

        /// <summary>
        /// Adds a piece with four corners in one colour. It is seen from where they go round against the clock.
        /// </summary>
        public void Add(in Vector4 color, Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
        {
            if (IsSeen(first, second, third))
            {
                patches.Add(new Patch(
                    plain, color, Whole(first), Whole(second), Whole(third), Whole(fourth), Eye));
            }
        }

        /// <summary>
        /// Adds an upright wall that is there only half way up, and fades to its upper and its lower rim. It is seen
        /// from the right side of one who goes along it.
        /// </summary>
        /// <param name="from">Where it begins, half way up.</param>
        /// <param name="to">Where it ends, as high.</param>
        /// <param name="rise">How far each rim is from there.</param>
        /// <param name="isDarker">Whether it has only half of its colour half way up.</param>
        public void AddWall(in Vector4 color, Vector3 from, Vector3 to, float rise, bool isDarker)
        {
            var up = new Vector3(0f, 0f, rise);
            if (IsSeen(from, to, to + up))
            {
                PatchPaint paint = isDarker ? shaded : plain;
                AddHalf(paint, color, from, to, -up);
                AddHalf(paint, color, from, to, up);
            }
        }

        private static PatchPaint MakePaint(Picture picture) =>
            new PatchPaint(picture, PatchBlend.Mixes, PatchDepth.Before, isRepeated: false, isInFog: false);

        // White at its left and half as bright at its right.
        private static Picture MakeShade() => new Picture(
            SHADE_WIDTH, 1, new[] { FULL, FULL, FULL, FULL, HALF, HALF, HALF, FULL }, false);

        private static PatchCorner Whole(Vector3 place) => new PatchCorner(place, Vector2.Zero);

        private void AddHalf(PatchPaint paint, in Vector4 color, Vector3 from, Vector3 to, Vector3 toRim) =>
            patches.Add(new Patch(
                paint, color, new PatchCorner(from + toRim, AT_RIM, 0f), new PatchCorner(to + toRim, AT_RIM, 0f),
                new PatchCorner(to, AT_MIDDLE), new PatchCorner(from, AT_MIDDLE), Eye));

        private bool IsSeen(Vector3 first, Vector3 second, Vector3 third) =>
            Vector3.Dot(Vector3.Cross(second - first, third - first), Eye - first) > 0f;
    }
}
