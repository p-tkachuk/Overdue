using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>What things sound like from the beginning.</summary>
    internal static class Sounds
    {
        private const int HUMS = 1;
        private const string BETWEEN_SOUNDS = ";";

        /// <summary>The sound that a thing makes all the time; null for none.</summary>
        /// <param name="name">Its class.</param>
        public static string HumOf(IReadOnlyDictionary<string, string> words, string name)
        {
            string sound = words.Read(MapKeys.SOUND);
            if (sound == null || !words.HasFlag(HUMS) || sound.Contains(BETWEEN_SOUNDS))
            {
                return null;
            }

            bool hasPauses = name == MapClasses.SPEAKER && words.ReadNumber(MapKeys.PAUSE) != 0;
            return hasPauses ? null : sound;
        }
    }
}
