namespace Overdue.Sounds
{
    /// <summary>A sound as its file has it. It never changes, and is one of two kinds.</summary>
    public sealed class Sound
    {
        /// <summary>One whose samples are here.</summary>
        public Sound(string name, float seconds, int rate, int channels, float[] samples)
        {
            Name = name;
            Seconds = seconds;
            Rate = rate;
            Channels = channels;
            Samples = samples;
        }

        /// <summary>One that is still packed, as an MP3.</summary>
        /// <param name="file">The file, for one that does not lie on the disk by itself; else null.</param>
        /// <param name="place">Where it lies on the disk; null when it does not.</param>
        public Sound(string name, float seconds, byte[] file, string place)
        {
            Name = name;
            Seconds = seconds;
            Packed = file;
            Place = place;
        }

        /// <summary>The path of its file among the game's files, by which it is told from others.</summary>
        public string Name { get; }

        /// <summary>How long it lasts.</summary>
        public float Seconds { get; }

        /// <summary>
        /// The samples from -1 to 1, those of the channels taking turns; null for one that is packed. Nobody writes into
        /// them.
        /// </summary>
        public float[] Samples { get; }

        /// <summary>How many samples a second each channel has; 0 for one that is packed, as is the next.</summary>
        public int Rate { get; }

        public int Channels { get; }

        /// <summary>Nobody writes into it.</summary>
        public byte[] Packed { get; }

        public string Place { get; }

        /// <summary>About how many bytes it takes up here.</summary>
        public long Size => (Samples?.Length ?? 0) * (long)sizeof(float) + (Packed?.Length ?? 0);
    }
}
