using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Maps;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// The lightmaps of all faces on one texture, beside each other in rows. A white sample lies among them for the
    /// faces that have none.
    /// </summary>
    internal sealed class LightAtlas : IDisposable
    {
        // Bytes that a lightmap has for each sample.
        private const int SAMPLE_SIZE = 3;

        private const int LEAST_WIDTH = 64;

        private readonly Dictionary<int, RectInt> placeOf = new Dictionary<int, RectInt>();
        private readonly byte[] samples;

        /// <param name="faces">Those that are drawn.</param>
        public LightAtlas(IEnumerable<Face> faces)
        {
            // The highest first, so that those in a row are about as high as each other.
            Face[] lit = faces.Where(HasLight).OrderByDescending(face => face.LightHeight).ToArray();
            long total = lit.Sum(face => (long)SamplesOf(face));
            int width = LEAST_WIDTH;
            while (width < SystemInfo.maxTextureSize && (long)width * width < total)
            {
                width *= 2;
            }

            int height = PlaceInRows(lit, width);
            samples = new byte[lit.Select(SamplesOf).DefaultIfEmpty().Max() * SAMPLE_SIZE];
            Texture = new Texture2D(width, height, TextureFormat.RGBA32, false, linear: true)
            {
                name = "Lightmaps",
                hideFlags = UnityObjects.HIDDEN,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
            };
            Pixels()[WhiteAt.y * width + WhiteAt.x] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0);
        }

        public Texture2D Texture { get; }

        private Vector2Int WhiteAt { get; set; }

        /// <summary>
        /// Where a face's light lies on the texture, in samples: its first one, and how many there are.
        /// </summary>
        public RectInt PlaceOf(Face face) =>
            placeOf.TryGetValue(face.Number, out RectInt place) ? place : new RectInt(WhiteAt, Vector2Int.one);

        /// <summary>
        /// Takes over the light of a face as it was at the last update. It is shown after <see cref="Send"/>. False for
        /// a face that is not drawn.
        /// </summary>
        public bool Paint(ILightmaps lightmaps, Face face)
        {
            if (!placeOf.TryGetValue(face.Number, out RectInt place))
            {
                return false;
            }

            Span<byte> painted = samples.AsSpan(0, place.width * place.height * SAMPLE_SIZE);
            lightmaps.Paint(face, painted);
            Span<Color32> pixels = Pixels();
            int from = 0;
            for (int row = place.y; row < place.yMax; row++)
            {
                int start = row * Texture.width;
                for (int column = place.x; column < place.xMax; column++)
                {
                    pixels[start + column] = new Color32(painted[from], painted[from + 1], painted[from + 2], 0);
                    from += SAMPLE_SIZE;
                }
            }

            return true;
        }

        /// <summary>Sends all of it to the graphics card.</summary>
        public void Send() => Texture.Apply(updateMipmaps: false);

        public void Dispose() => CoreUtils.Destroy(Texture);

        private static bool HasLight(Face face) => SamplesOf(face) > 0;

        private static int SamplesOf(Face face) => face.LightWidth * face.LightHeight;

        // Gives each of them its place, and the white sample the last one. Returns how high all rows are together.
        private int PlaceInRows(Face[] lit, int width)
        {
            var at = new Vector2Int(0, 0);
            int rowHeight = 1;
            foreach (Face face in lit)
            {
                MoveToRoom(face.LightWidth);
                placeOf[face.Number] = new RectInt(at.x, at.y, face.LightWidth, face.LightHeight);
                at.x += face.LightWidth;
                rowHeight = Math.Max(rowHeight, face.LightHeight);
            }

            MoveToRoom(1);
            WhiteAt = at;
            return at.y + rowHeight;

            void MoveToRoom(int needed)
            {
                if (at.x + needed > width)
                {
                    at = new Vector2Int(0, at.y + rowHeight);
                    rowHeight = 1;
                }
            }
        }

        private Span<Color32> Pixels()
        {
            NativeArray<Color32> pixels = Texture.GetPixelData<Color32>(0);
            return pixels.AsSpan();
        }
    }
}
