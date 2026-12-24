using System;
using System.Linq;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>The samples that a map's file has for a face: a lightmap for each lamp that shines on it.</summary>
    internal sealed class FaceLight
    {
        /// <summary>A face has no more lamps than this.</summary>
        public const int MOST_LAMPS = 4;

        /// <summary>Bytes for each sample: red, green and blue.</summary>
        public const int SAMPLE_SIZE = 3;

        private readonly byte[] samples;
        private readonly int start;
        private readonly byte[] lamps;

        public FaceLight(MapFile map, FileFace face)
        {
            Grid = new LightGrid(map.Finishes[face.Finish], face.Outline);
            samples = map.Light;
            start = face.LightOffset;
            lamps = face.Lamps.ToArray();

            // In a damaged map the size can be beyond all whole numbers.
            double size = Grid.Width * Grid.Height * SAMPLE_SIZE * lamps.Length;
            HasSamples = start >= 0 && lamps.Length > 0 && size <= samples.Length - start;
            Width = HasSamples ? (int)Grid.Width : 0;
            Height = HasSamples ? (int)Grid.Height : 0;
        }

        /// <summary>How the samples lie on the face, whether there are any or not.</summary>
        public LightGrid Grid { get; }

        /// <summary>Whether the file has all of them.</summary>
        public bool HasSamples { get; }

        /// <summary>Samples beside each other; 0 when it has none.</summary>
        public int Width { get; }

        /// <summary>Samples below each other; 0 when it has none.</summary>
        public int Height { get; }

        /// <summary>The numbers of the lamps. One can be there twice, and counts twice.</summary>
        public ReadOnlySpan<byte> Lamps => lamps;

        /// <summary>The light of all lamps at a sample, 255 being full.</summary>
        /// <param name="number">The sample's number, row by row from the top.</param>
        /// <param name="strengths">How strong each of the face's lamps is.</param>
        public Vector3 Sum(int number, ReadOnlySpan<float> strengths)
        {
            Vector3 sum = Vector3.Zero;
            int at = start + number * SAMPLE_SIZE;
            for (int lamp = 0; lamp < lamps.Length; lamp++)
            {
                sum += new Vector3(samples[at], samples[at + 1], samples[at + 2]) * strengths[lamp];
                at += Width * Height * SAMPLE_SIZE;
            }

            return sum;
        }
    }
}
