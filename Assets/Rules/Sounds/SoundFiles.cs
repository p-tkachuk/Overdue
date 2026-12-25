using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Sounds
{
    /// <summary>Finds the file that a name means, and reads it.</summary>
    public sealed class SoundFiles : ISoundFiles
    {
        private readonly IGameFiles files;

        public SoundFiles(IGameFiles files)
        {
            this.files = files;
        }

        /// <inheritdoc/>
        public Sound Read(string name)
        {
            foreach (string path in SoundPath.Of(name))
            {
                if (files.TryRead(path, out byte[] file))
                {
                    return SoundPath.IsPacked(path) ? ReadPacked(path, file) : ReadWave(path, file);
                }
            }

            return null;
        }

        private static Sound ReadWave(string path, byte[] file)
        {
            Sound sound = WavReader.Read(path, file);
            FormatGuard.Require(sound.Samples.Length > 0, "The sound has no samples.");
            return sound;
        }

        private Sound ReadPacked(string path, byte[] file)
        {
            float seconds = PackedLength.Of(file);
            return files.TryFind(path, out string place)
                ? new Sound(path, seconds, null, place)
                : new Sound(path, seconds, file, null);
        }
    }
}
