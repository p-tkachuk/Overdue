using System;
using System.Collections.Generic;
using Overdue.Animations;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>
    /// The decoded sounds. Each is there under any name, a second long, except for those that a test makes another way:
    /// by <see cref="Lasts"/>, or by beginning the name with "no".
    /// </summary>
    internal sealed class SoundStore : IKept<Sound>
    {
        private readonly Dictionary<string, Sound> sounds =
            new Dictionary<string, Sound>(StringComparer.OrdinalIgnoreCase);

        public bool IsReady { get; set; } = true;

        /// <summary>What was asked for ahead.</summary>
        public List<string> Awaited { get; } = new List<string>();

        public bool IsRead(string path) => true;

        public Sound Get(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("There is no sound without a name.", nameof(path));
            }

            if (path.StartsWith("no", StringComparison.Ordinal))
            {
                return null;
            }

            if (!sounds.TryGetValue(path, out Sound sound))
            {
                sounds[path] = sound = path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
                    ? new Sound(path, 1f, new byte[1], null)
                    : new Sound(path, 1f, 10, 1, new float[10]);
            }

            return sound;
        }

        public void Ahead(string path)
        {
            lock (Awaited)
            {
                Awaited.Add(path);
            }
        }

        public void Lasts(string name, float seconds) =>
            sounds[name] = new Sound(name, seconds, 10, 1, new float[(int)(seconds * 10f)]);
    }

    /// <summary>The game's files, which are only here.</summary>
    internal sealed class SoundDisk : IGameFiles
    {
        /// <summary>By their paths.</summary>
        public Dictionary<string, byte[]> Files { get; } =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The paths of those that lie on the disk by themselves.</summary>
        public HashSet<string> Loose { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string Folder => "game";

        public bool TryRead(string path, out byte[] file) => Files.TryGetValue(path, out file);

        public bool TryFind(string path, out string place)
        {
            place = Loose.Contains(path) ? "game/" + path : null;
            return place != null;
        }

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>The variables, of which there are no other than those that somebody has added or set.</summary>
    internal sealed class SoundSettings : ISettings
    {
        private readonly Dictionary<string, string> texts =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public int Changes { get; private set; }

        public string User => null;

        public void Add(string name, string start)
        {
            if (texts.TryAdd(name, start))
            {
                Changes++;
            }
        }

        public string Text(string name) => texts.TryGetValue(name, out string text) ? text : string.Empty;

        public float Number(string name) => float.TryParse(
            Text(name), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture,
            out float number) ? number : 0f;

        public void Set(string name, string value)
        {
            texts[name] = value;
            Changes++;
        }

        public void Set(string name, float value) =>
            Set(name, value.ToString(System.Globalization.CultureInfo.InvariantCulture));

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>Says how far the leader is in his round, as a test wants it.</summary>
    internal sealed class SoundWalk : IAnimationsRun
    {
        /// <summary>From 0 to below 1; null while nobody walks.</summary>
        public float? Share { get; set; }

        public bool IsWalking(Entity entity, out float share)
        {
            share = Share ?? 0f;
            return Share != null;
        }

        public void Frame() => throw new NotSupportedException("Play asks for that.");

        public float SecondsOf(Entity entity, string sequence) => throw new NotSupportedException();
    }
}
