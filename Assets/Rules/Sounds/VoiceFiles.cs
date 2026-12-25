using System;
using System.Collections.Generic;
using Overdue.Basics;
using Overdue.Files;

namespace Overdue.Sounds
{
    /// <summary>
    /// Reads the files of voices and lips. Each is asked for once until all are forgotten, also one that is missing.
    /// </summary>
    internal sealed class VoiceFiles
    {
        private const string FOLDER = "sound/";
        private const string LIPS = ".lip";

        private readonly IGameFiles files;
        private readonly Dictionary<string, VoiceText> known =
            new Dictionary<string, VoiceText>(StringComparer.OrdinalIgnoreCase);

        public VoiceFiles(IGameFiles files)
        {
            this.files = files;
        }

        /// <summary>What the file of a voice says, with its lips; null for none, and for one without a voice.</summary>
        public VoiceText Find(string scene)
        {
            if (string.IsNullOrEmpty(scene))
            {
                return null;
            }

            if (!known.TryGetValue(scene, out VoiceText text))
            {
                string words = Read(FOLDER + scene);
                text = words == null ? null : VoiceText.Read(words, ReadLips);
                known.Add(scene, text);
            }

            return text;
        }

        public void Forget() => known.Clear();

        private Lips ReadLips(string name)
        {
            string lines = Read(FOLDER + name + LIPS);
            return lines == null ? null : Lips.Read(lines);
        }

        private string Read(string path) =>
            files.TryRead(path, out byte[] file) ? GameText.ENCODING.GetString(file) : null;
    }
}
