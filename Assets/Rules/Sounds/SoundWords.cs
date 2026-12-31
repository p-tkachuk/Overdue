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

        private const char BETWEEN_SOUNDS = ';';
        private const string CLASS = "classname";
        private const string SPEAKER = "target_speaker";
        private const string TRAIN = "func_train";
        private const string FLAGS = "spawnflags";
        private const string VOLUME = "volume";
        private const string ATTENUATION = "attenuation";
        private const string NEAR = "min";
        private const string FAR = "max";
        private const string FLAT = "force_2d";

        private const float USUAL_VOLUME = 0.5f;
        private const float ATTENUATION_OF_SPEAKER = 1f;
        private const float MOST_ATTENUATION = 4f;
        private const double EVERYWHERE = -1;

        // The two flags of the map that, as the game goes, have somebody heard only in sight.
        private const int FIRST = 1;
        private const int SECOND = 2;

        public static bool IsSpeaker(Entity entity) =>
            string.Equals(Text(entity, CLASS), SPEAKER, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Whether what it hums is of its way, and not what it is heard with from the beginning: its noise names the
        /// sounds of setting out, of the way and of arriving.
        /// </summary>
        public static bool HumsOnItsWay(Entity entity) =>
            !IsSpeaker(entity) && Text(entity, NOISE).IndexOf(BETWEEN_SOUNDS) >= 0;

        /// <summary>
        /// When somebody is heard only while he is in sight of the ear. The game has it so for whoever has one of two
        /// flags at the time, and changes them itself for some. A speaker that is switched has one of them, on or off;
        /// with both it is heard once and has none. A train has the first while it is on, whatever the map gave it, and
        /// keeps it at the end of its way when it was called there. Everybody else has what the map gave him.
        /// </summary>
        public static SightNeed SightNeedOf(Entity entity)
        {
            long flags = (long)Number(entity, FLAGS) & (FIRST | SECOND);
            if (IsSpeaker(entity))
            {
                return flags == FIRST || flags == SECOND ? SightNeed.Always : SightNeed.Never;
            }

            if (string.Equals(Text(entity, CLASS), TRAIN, StringComparison.OrdinalIgnoreCase))
            {
                return (flags & SECOND) != 0 ? SightNeed.Always : SightNeed.WhileOn;
            }

            return flags != 0 ? SightNeed.Always : SightNeed.Never;
        }

        /// <summary>How loud it is close by; also for nobody.</summary>
        public static float VolumeOf(Entity entity)
        {
            if (entity == null)
            {
                return 1f;
            }

            double volume = Number(entity, VOLUME);
            if (volume > 0 && volume <= 1)
            {
                return (float)volume;
            }

            // One beyond the range is as good as none for a speaker, and the end of the range for others.
            bool isBeyond = volume < 0 || volume > 1;
            return isBeyond && !IsSpeaker(entity) ? Shares.Of((float)volume) : USUAL_VOLUME;
        }

        /// <summary>
        /// What the distance leaves of it. Two distances of its own count before an attenuation. Without either a
        /// speaker gets softer, and everything else is the same everywhere.
        /// </summary>
        public static Reach ReachOf(Entity entity)
        {
            double near = Number(entity, NEAR);
            double far = Number(entity, FAR);
            return near != 0 && far != 0
                ? Reach.Between((float)near, (float)far, Number(entity, FLAT) != 0)
                : new Reach(Reach.InSteps(AttenuationOf(entity)));
        }

        /// <summary>The number that a word begins with; 0 without the word.</summary>
        public static double Number(Entity entity, string key) => LeadingNumber.Of(Text(entity, key));

        /// <summary>A word; empty when there is none.</summary>
        public static string Text(Entity entity, string key) =>
            entity?.Words != null && entity.Words.TryGetValue(key, out string text) && text != null
                ? text
                : string.Empty;

        // How fast it gets softer with the distance; 0 for not at all.
        private static float AttenuationOf(Entity entity)
        {
            double attenuation = Number(entity, ATTENUATION);
            if (attenuation == EVERYWHERE)
            {
                return 0f;
            }

            if (attenuation == 0 || double.IsNaN(attenuation))
            {
                return entity == null || IsSpeaker(entity) ? ATTENUATION_OF_SPEAKER : 0f;
            }

            return Math.Min((float)attenuation, MOST_ATTENUATION);
        }
    }

    /// <summary>When somebody is heard only while he is in sight of the ear.</summary>
    internal enum SightNeed
    {
        Never,

        /// <summary>While he is on or counts as on, as his record says it.</summary>
        WhileOn,

        Always,
    }
}
