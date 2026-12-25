using System;

namespace Overdue.Sounds
{
    /// <summary>The file of a voice: what is heard, and whose lips move how.</summary>
    internal sealed class VoiceText
    {
        /// <summary>So many can speak in one voice.</summary>
        public const int MOST_ACTORS = 10;

        private const string SOUND = "soundfile=";
        private const string ACTOR = "actor";
        private const char IS = '=';

        // The game names a packed voice where it has only one that is not.
        private const string PACKED = ".mp3";
        private const string UNPACKED = ".wav";

        private static readonly char[] BETWEEN = { ' ', '\t', '\r', '\n' };

        private readonly string[] names = new string[MOST_ACTORS];
        private readonly Lips[] lips = new Lips[MOST_ACTORS];

        private VoiceText()
        {
        }

        /// <summary>The name of what is heard.</summary>
        public string Sound { get; private set; }

        /// <summary>The name that counts when no sound has the first; null for none.</summary>
        public string OtherSound => Sound.EndsWith(PACKED, StringComparison.OrdinalIgnoreCase)
            ? Sound.Substring(0, Sound.Length - PACKED.Length) + UNPACKED
            : null;

        /// <summary>The lips of one who speaks, counted from 0; null for none.</summary>
        public Lips LipsOf(int actor) => actor < MOST_ACTORS ? lips[actor] : null;

        /// <param name="readLips">Gives the lips of a name, or null.</param>
        /// <returns>Null for a text that names no voice.</returns>
        public static VoiceText Read(string text, Func<string, Lips> readLips)
        {
            var voice = new VoiceText();
            foreach (string word in text.Split(BETWEEN, StringSplitOptions.RemoveEmptyEntries))
            {
                int end = word.IndexOf(IS) + 1;
                string value = word.Substring(end);
                if (value.Length == 0)
                {
                    continue;
                }

                if (word.StartsWith(SOUND, StringComparison.OrdinalIgnoreCase))
                {
                    voice.Sound = value;
                }
                else if (TryActor(word.Substring(0, end), out int actor))
                {
                    voice.names[actor] = value;
                }
            }

            if (voice.Sound == null)
            {
                return null;
            }

            for (int actor = 0; actor < MOST_ACTORS; actor++)
            {
                voice.lips[actor] = voice.names[actor] == null ? null : readLips(voice.names[actor]);
            }

            return voice;
        }

        // Which one a word such as "actor2=" means, counted from 0.
        private static bool TryActor(string key, out int actor)
        {
            for (actor = 0; actor < MOST_ACTORS; actor++)
            {
                if (string.Equals(key, ACTOR + (actor + 1) + IS, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
