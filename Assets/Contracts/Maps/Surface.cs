using System.Collections.Generic;

namespace Overdue.Maps
{
    /// <summary>How a surface hides what is behind it.</summary>
    public enum Cover
    {
        /// <summary>Wholly.</summary>
        Solid,

        /// <summary>
        /// Wholly where the picture's alpha is half or more, and not at all elsewhere: a grate, or leaves.
        /// </summary>
        CutOut,

        /// <summary>By the picture's alpha times <see cref="Surface.Opacity"/>: glass, or water.</summary>
        SeeThrough,
    }

    /// <summary>
    /// How a face looks: its colour is the picture's, times <see cref="Brightness"/>, times its lightmap if it has one.
    /// </summary>
    public sealed class Surface
    {
        public Surface(
            IReadOnlyList<string> pictures, float picturesPerSecond, Cover cover, float brightness, float opacity,
            float drift, bool isWater, float wave, bool isWaveShaded)
        {
            Pictures = pictures;
            PicturesPerSecond = picturesPerSecond;
            Cover = cover;
            Brightness = brightness;
            Opacity = opacity;
            Drift = drift;
            IsWater = isWater;
            Wave = wave;
            IsWaveShaded = isWaveShaded;
        }

        /// <summary>
        /// The names of the pictures it shows in turn, such as "textures/bricks/wall"; mostly one. Whether there is a
        /// picture of a name is not said.
        /// </summary>
        public IReadOnlyList<string> Pictures { get; }

        /// <summary>How fast they take turns, all surfaces in step from the first; 0 for a single one.</summary>
        public float PicturesPerSecond { get; }

        public Cover Cover { get; }

        public float Brightness { get; }

        public float Opacity { get; }

        /// <summary>
        /// How many times its own size the picture moves in a second: to the right, and on water to the right and down.
        /// </summary>
        public float Drift { get; }

        /// <summary>
        /// Whether it is water, lava or slime. The picture then ripples, and takes up 64 pixels of
        /// <see cref="Corner.OnPicture"/> whatever its size.
        /// </summary>
        public bool IsWater { get; }

        /// <summary>How high the waves of water go, from 0, for still water, to 1.</summary>
        public float Wave { get; }

        /// <summary>
        /// Whether the waves shade it. Its brightness then goes up and down with them, in place of
        /// <see cref="Brightness"/>.
        /// </summary>
        public bool IsWaveShaded { get; }
    }
}
