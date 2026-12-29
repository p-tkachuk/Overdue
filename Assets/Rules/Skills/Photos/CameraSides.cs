using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Skills
{
    /// <summary>
    /// Covers what a wide window shows to the left and to the right of the photo camera. The game has nothing for
    /// that, so the metal of the camera's own frame goes on there. A window of the game's shape shows none of it.
    /// </summary>
    internal static class CameraSides
    {
        // So many pixels from its rim the frame is plain metal from top to bottom. That one column is drawn out to the
        // side, with the rims that it has above and below.
        private const int METAL = 10;

        // It gets darker on this way from the camera, down to this share of its colours, and then stays so.
        private const float SHADED = 107f;
        private const float DARK = 0.45f;

        // Beyond the rim of every window there is.
        private const float FAR = 20000f;

        /// <summary>Adds what lies beside a picture of the camera, if that has its left or its right rim.</summary>
        /// <param name="part">The picture in its own size, as it lies on the screen.</param>
        public static void Paint(List<Cutout> to, in Cutout part)
        {
            if (part.First.Place.X == 0f)
            {
                Paint(to, part, 0f, -1f, METAL);
            }
            else if (part.Third.Place.X == Cutout.SCREEN_WIDTH)
            {
                Paint(to, part, Cutout.SCREEN_WIDTH, 1f, part.Picture.Width - 1 - METAL);
            }
        }

        /// <param name="rim">Where the camera ends.</param>
        /// <param name="way">1 to the right, -1 to the left.</param>
        /// <param name="column">That of the picture which is drawn out.</param>
        private static void Paint(List<Cutout> to, in Cutout part, float rim, float way, int column)
        {
            float top = part.First.Place.Y;
            float bottom = MathF.Min(part.Third.Place.Y, Cutout.SCREEN_HEIGHT);
            var partFrom = new Vector2(column, 0f);
            var partTo = new Vector2(column + 1, bottom - top);
            Cutout one = part;
            Add(rim, 1f, rim + way * SHADED, DARK);
            Add(rim + way * SHADED, DARK, rim + way * FAR, DARK);

            void Add(float near, float lightNear, float far, float lightFar) => to.Add(new Cutout(
                one.Picture, Corner(near, top, lightNear), Corner(far, top, lightFar), Corner(far, bottom, lightFar),
                Corner(near, bottom, lightNear), partFrom, partTo, isFree: true, one.Played));
        }

        private static CutoutCorner Corner(float left, float top, float light) =>
            new CutoutCorner(new Vector2(left, top), new Vector4(light, light, light, 1f));
    }
}
