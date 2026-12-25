using System;
using System.Collections.Generic;

namespace Overdue.Tests
{
    /// <summary>What Unity has mixed for the two speakers, and what can be told of it.</summary>
    internal sealed class MixedSound
    {
        /// <summary>How many samples a second each speaker gets.</summary>
        public const int RATE = 48000;

        public List<float> Left { get; } = new List<float>();

        public List<float> Right { get; } = new List<float>();

        public void Clear()
        {
            Left.Clear();
            Right.Clear();
        }

        /// <summary>How loud a tone of this height is on the left, from 0 to 1.</summary>
        public float OnTheLeft(float hertz) => Loudness(Left, hertz);

        public float OnTheRight(float hertz) => Loudness(Right, hertz);

        /// <summary>The loudest sample of both, after so many seconds.</summary>
        public float Loudest(float after = 0f)
        {
            float loudest = 0f;
            for (int index = (int)(after * RATE); index < Left.Count; index++)
            {
                loudest = Math.Max(loudest, Math.Max(Math.Abs(Left[index]), Math.Abs(Right[index])));
            }

            return loudest;
        }

        /// <summary>The largest step from one sample to the next on the left. A crack is one.</summary>
        public float LargestStep()
        {
            float largest = 0f;
            for (int index = 1; index < Left.Count; index++)
            {
                largest = Math.Max(largest, Math.Abs(Left[index] - Left[index - 1]));
            }

            return largest;
        }

        /// <summary>The largest step that a tone of this height and loudness has by itself.</summary>
        public static float StepOf(float hertz, float loudness) =>
            (float)(loudness * 2 * Math.PI * hertz / RATE);

        // The share of one tone in all of it. The edges count less, so that tones 100 hertz apart are told from each
        // other in five frames.
        private static float Loudness(List<float> samples, float hertz)
        {
            double along = 0;
            double across = 0;
            for (int index = 0; index < samples.Count; index++)
            {
                double weight = 1 - Math.Cos(2 * Math.PI * index / samples.Count);
                double angle = 2 * Math.PI * hertz * index / RATE;
                along += weight * samples[index] * Math.Cos(angle);
                across += weight * samples[index] * Math.Sin(angle);
            }

            return samples.Count == 0 ? 0f : (float)(2 * Math.Sqrt(along * along + across * across) / samples.Count);
        }
    }
}
