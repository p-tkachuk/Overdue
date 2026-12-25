using System;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>What the words of somebody or something in the level say about how it is heard.</summary>
    internal static class SoundWords
    {
        public const string NOISE = "noise";
        public const string SECOND_NOISE = "noise2";
        public const string WAIT = "wait";
        public const string RANDOM = "random";

        private const string CLASS = "classname";
        private const string SPEAKER = "target_speaker";
        private const string VOLUME = "volume";
        private const string ATTENUATION = "attenuation";

        private const float VOLUME_OF_SPEAKER = 0.5f;
        private const double EVERYWHERE = -1;

        public static bool IsSpeaker(Entity entity) =>
            string.Equals(Text(entity, CLASS), SPEAKER, StringComparison.OrdinalIgnoreCase);

        /// <summary>How loud it is close by; also for nobody.</summary>
        public static float VolumeOf(Entity entity)
        {
            double volume = Number(entity, VOLUME);
            if (volume > 0 && volume <= 1)
            {
                return (float)volume;
            }

            return entity != null && IsSpeaker(entity) ? VOLUME_OF_SPEAKER : 1f;
        }

        /// <summary>How fast it gets softer with the distance; 0 for not at all.</summary>
        public static float AttenuationOf(Entity entity)
        {
            double attenuation = Number(entity, ATTENUATION);
            if (attenuation == EVERYWHERE)
            {
                return 0f;
            }

            return attenuation == 0 || double.IsNaN(attenuation) ? 1f : (float)attenuation;
        }

        /// <summary>The number that a word begins with; 0 without the word.</summary>
        public static double Number(Entity entity, string key) => LeadingNumber.Of(Text(entity, key));

        /// <summary>A word; empty when there is none.</summary>
        public static string Text(Entity entity, string key) =>
            entity?.Words != null && entity.Words.TryGetValue(key, out string text) && text != null
                ? text
                : string.Empty;
    }
}
