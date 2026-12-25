using System;
using System.IO;
using System.Linq;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Tones to listen for. No recording is needed for them.</summary>
    internal static class MadeUpSounds
    {
        /// <summary>How loud the samples of all of them are.</summary>
        public const float LOUDNESS = 0.2f;

        /// <summary>Unity gives each speaker so much of a recording with one channel that is heard from both.</summary>
        public const float OF_BOTH = 0.7071f;

        /// <summary>How long each height of <see cref="Stairs"/> lasts, and of <see cref="PackedStairs"/>.</summary>
        public const float STAIR = 0.2f;

        public const int STAIRS = 10;

        private const int RATE = 22050;
        private const float LOWEST = 400f;
        private const float HIGHER = 200f;

        // What packed stairs last: more than the ten, as an MP3 is made of whole frames.
        private const float PACKED_SECONDS = 79 * 576f / RATE;

        /// <summary>One tone. Its end fits to its beginning when the seconds times the height are whole.</summary>
        public static Sound Tone(float hertz, float seconds = 1f, float loudness = LOUDNESS)
        {
            float[] samples = new float[(int)(seconds * RATE)];
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = loudness * Wave(hertz, index);
            }

            return new Sound($"sound/made/up_{hertz}.wav", seconds, RATE, 1, samples);
        }

        /// <summary>One with a tone on each side.</summary>
        public static Sound Pair(float left, float right)
        {
            float[] samples = new float[2 * RATE];
            for (int index = 0; index < RATE; index++)
            {
                samples[2 * index] = LOUDNESS * Wave(left, index);
                samples[2 * index + 1] = LOUDNESS * Wave(right, index);
            }

            return new Sound("sound/made/pair.wav", 1f, RATE, 2, samples);
        }

        /// <summary>One that gets higher five times a second, so that one hears how far on it is.</summary>
        public static Sound Stairs()
        {
            float[] samples = new float[(int)(STAIRS * STAIR * RATE)];
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = LOUDNESS * Wave(HeightOf((int)(index / (STAIR * RATE))), index);
            }

            return new Sound("sound/made/stairs.wav", STAIRS * STAIR, RATE, 1, samples);
        }

        /// <summary>The same as an MP3 that lies nowhere by itself.</summary>
        public static Sound PackedStairs() =>
            new Sound("sound/made/stairs.mp3", PACKED_SECONDS, MadeUpPacked.Stairs(), null);

        /// <summary>The same, but it is said to be longer than it is.</summary>
        public static Sound PackedStairsSaidToLast(float seconds) =>
            new Sound("sound/made/stairs.mp3", seconds, MadeUpPacked.Stairs(), null);

        /// <summary>The same as an MP3 on the disk.</summary>
        public static Sound PackedStairs(string place)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(place));
            File.WriteAllBytes(place, MadeUpPacked.Stairs());
            return new Sound("music/made/stairs.mp3", PACKED_SECONDS, null, place);
        }

        /// <summary>The same over and over, for so many times as long.</summary>
        public static Sound LongPacked(int times) => new Sound(
            "music/made/long.mp3",
            PACKED_SECONDS * times,
            Enumerable.Repeat(MadeUpPacked.Stairs(), times).SelectMany(bytes => bytes).ToArray(),
            null);

        /// <summary>How high the stair of this number is.</summary>
        public static float HeightOf(int stair) => LOWEST + HIGHER * stair;

        /// <summary>The number of the stair that is heard the loudest; -1 when none is.</summary>
        public static int StairIn(MixedSound mixed)
        {
            int loudest = Enumerable.Range(0, STAIRS).OrderByDescending(stair => Loudness(mixed, stair)).First();
            return Loudness(mixed, loudest) > LOUDNESS / 10 ? loudest : -1;
        }

        /// <summary>The stair that is heard in five frames which end when a recording is so far on.</summary>
        public static int StairAt(float end) => (int)((end - 2.5f * SoundRoom.FRAME) / STAIR);

        /// <summary>Whether this stair is heard, also beside others.</summary>
        public static bool IsIn(MixedSound mixed, int stair) => Loudness(mixed, stair) > LOUDNESS / 3;

        private static float Loudness(MixedSound mixed, int stair) =>
            mixed.OnTheLeft(HeightOf(stair)) + mixed.OnTheRight(HeightOf(stair));

        private static float Wave(float hertz, int index) => (float)Math.Sin(2 * Math.PI * hertz * index / RATE);
    }
}
