using System;
using System.IO;
using Overdue.Basics;

namespace Overdue.Sounds
{
    /// <summary>
    /// Reads uncompressed PCM ".wav" files of 8 or 16 bits, the only kinds in the game's sound archive.
    /// </summary>
    internal static class WavReader
    {
        private const int RIFF_HEADER_SIZE = 12;
        private const int CHUNK_HEADER_SIZE = 8;
        private const int FORMAT_SIZE = 16;
        private const int PCM_FORMAT = 1;
        private const int EIGHT_BIT_SILENCE = 128;
        private const float EIGHT_BIT_REACH = 128f;
        private const float SIXTEEN_BIT_REACH = 32768f;

        /// <param name="name">What the sound is to be called.</param>
        /// <exception cref="InvalidDataException">The data is damaged or of another kind.</exception>
        public static Sound Read(string name, byte[] data)
        {
            FormatGuard.Require(
                data.Length >= RIFF_HEADER_SIZE && Names(data, 0, "RIFF") && Names(data, 8, "WAVE"),
                "Not a WAVE file.");
            int channels = 0;
            int sampleRate = 0;
            int bits = 0;
            long position = RIFF_HEADER_SIZE;
            while (position + CHUNK_HEADER_SIZE <= data.Length)
            {
                int start = (int)position;
                long length = BitConverter.ToUInt32(data, start + 4);
                int body = start + CHUNK_HEADER_SIZE;
                if (Names(data, start, "fmt "))
                {
                    FormatGuard.Require(length >= FORMAT_SIZE, "The format chunk is too short.");
                    FormatGuard.RequireRange(data.Length, body, FORMAT_SIZE, "Format chunk");
                    FormatGuard.Require(BitConverter.ToUInt16(data, body) == PCM_FORMAT, "The sound is compressed.");
                    channels = BitConverter.ToUInt16(data, body + 2);
                    sampleRate = BitConverter.ToInt32(data, body + 4);
                    bits = BitConverter.ToUInt16(data, body + 14);
                    FormatGuard.Require(channels > 0 && sampleRate > 0, "The sound has no channel or no rate.");
                    FormatGuard.Require(bits == 8 || bits == 16, $"{bits} bits a sample are not read.");
                }
                else if (Names(data, start, "data"))
                {
                    FormatGuard.Require(bits != 0, "The samples come before their format.");
                    // Some files claim more than they hold; what is there is played.
                    int held = (int)Math.Min(length, data.Length - body);
                    float[] samples = ReadSamples(data, body, held, bits, channels);
                    float seconds = samples.Length / channels / (float)sampleRate;
                    return new Sound(name, seconds, sampleRate, channels, samples);
                }

                // A chunk of odd length is followed by a byte of padding.
                position = body + length + (length & 1);
            }

            throw new InvalidDataException("The file holds no samples.");
        }

        // Whole frames only: one sample for every channel.
        private static float[] ReadSamples(byte[] data, int start, int length, int bits, int channels)
        {
            int size = bits / 8;
            var samples = new float[length / (size * channels) * channels];
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = bits == 8
                    ? (data[start + index] - EIGHT_BIT_SILENCE) / EIGHT_BIT_REACH
                    : BitConverter.ToInt16(data, start + index * size) / SIXTEEN_BIT_REACH;
            }

            return samples;
        }

        private static bool Names(byte[] data, int position, string name)
        {
            for (int index = 0; index < name.Length; index++)
            {
                if (data[position + index] != name[index])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
