using Overdue.Showing;
using UnityEngine;

namespace Overdue.Unity.Interface
{
    /// <summary>
    /// Where the game's screen lies in a picture: as large as it fits in, and in the middle.
    /// </summary>
    internal readonly struct GameScreen
    {
        /// <param name="width">That of the picture, in pixels.</param>
        /// <param name="height">That of the picture, in pixels.</param>
        public GameScreen(float width, float height)
        {
            // Asked in this way, all numbers up to the last step are whole ones when the sizes are.
            float tooWide = width * Cutout.SCREEN_HEIGHT - height * Cutout.SCREEN_WIDTH;
            Scale = tooWide > 0 ? height / Cutout.SCREEN_HEIGHT : width / Cutout.SCREEN_WIDTH;
            Left = RestBefore(tooWide, Cutout.SCREEN_HEIGHT);
            Top = RestBefore(-tooWide, Cutout.SCREEN_WIDTH);
            Right = Mathf.Round(width - Left - Cutout.SCREEN_WIDTH * Scale);
        }

        /// <summary>How many pixels of the picture one of the game's screen is wide and high.</summary>
        public float Scale { get; }

        /// <summary>Whole pixels of the picture on the left of it.</summary>
        public float Left { get; }

        /// <summary>Whole pixels of the picture on the right of it.</summary>
        public float Right { get; }

        /// <summary>Whole pixels of the picture above it.</summary>
        public float Top { get; }

        /// <summary>Whether each of its pixels is as many whole ones of the picture.</summary>
        public bool IsWhole => Mathf.RoundToInt(Cutout.SCREEN_WIDTH * Scale) % (int)Cutout.SCREEN_WIDTH == 0;

        // The half of what is left over, which is there on both sides.
        private static float RestBefore(float tooMuch, float parts) =>
            tooMuch > 0 ? Mathf.Floor(tooMuch / (parts * 2)) : 0;
    }
}
