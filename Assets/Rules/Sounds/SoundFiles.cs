using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Files;
using Overdue.Settings;

namespace Overdue.Sounds
{
    /// <summary>Finds the file that a name means, and reads it.</summary>
    public sealed class SoundFiles : ISoundFiles
    {
        private readonly IGameFiles files;
        private readonly Choices choices;

        /// <param name="choices">The player's; null for those at the start.</param>
        public SoundFiles(IGameFiles files, Choices choices = null)
        {
            this.files = files;
            this.choices = choices ?? new Choices();
        }

        /// <inheritdoc/>
        public Sound Read(string name) =>
            ReadFirst(SoundPath.Of(name))
            ?? (choices.MendsMissingSounds ? ReadFirst(SoundNameMend.Of(SoundPath.Of(name))) : null);

        // Null when there is none of them.
        private Sound ReadFirst(IEnumerable<string> paths)
        {
            foreach (string path in paths)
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
