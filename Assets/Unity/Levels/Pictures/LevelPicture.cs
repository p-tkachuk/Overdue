using System;
using Overdue.Pictures;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>A picture on the graphics card. It keeps no pixels in main memory.</summary>
    internal class LevelPicture : IDisposable
    {
        // Unity's setting for how sharp a picture is at a slant counts for all textures but those that have 0.
        private const int SHARP_AT_A_SLANT = 1;
        private const int AS_IT_IS = 0;

        /// <param name="isMoving">Whether other pixels follow.</param>
        protected LevelPicture(
            string name, Picture picture, bool hasCopies, FilterMode filter, TextureWrapMode wrap, bool isMoving)
        {
            Texture = new Texture2D(
                picture.Width, picture.Height, TextureFormat.RGBA32, hasCopies, linear: true)
            {
                name = name,
                hideFlags = UnityObjects.HIDDEN,
                filterMode = filter,
                wrapMode = wrap,

                anisoLevel = SHARP_AT_A_SLANT,
            };

            // Both have the top row where they begin, as the corners of faces count downwards.
            Texture.SetPixelData(picture.Pixels, 0);
            Texture.Apply(updateMipmaps: hasCopies, makeNoLongerReadable: !isMoving);
        }

        public Texture2D Texture { get; }

        /// <summary>A picture that stands still.</summary>
        public static LevelPicture Of(string name, Picture picture, PictureKind kind)
        {
            bool hasCopies = kind == PictureKind.OnFaces || kind == PictureKind.UpToRim;
            var made = new LevelPicture(
                name, picture, hasCopies, hasCopies ? FilterMode.Trilinear : FilterMode.Bilinear, WrapOf(kind), false);
            if (kind == PictureKind.OfSky)
            {
                // Or it would blend many pixels into one wherever the sky is squeezed, as smaller copies do.
                made.Texture.anisoLevel = AS_IT_IS;
            }

            return made;
        }

        /// <summary>The same in squares, for the one that stands for all that are missing.</summary>
        public static LevelPicture InSquares(string name, Picture picture, PictureKind kind) =>
            new LevelPicture(name, picture, false, FilterMode.Point, WrapOf(kind), false);

        public void Dispose() => CoreUtils.Destroy(Texture);

        private static TextureWrapMode WrapOf(PictureKind kind) =>
            kind == PictureKind.OfSky || kind == PictureKind.UpToRim ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
    }
}
