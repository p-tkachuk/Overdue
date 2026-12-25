using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>Where the block of an entity has what, behind its head. Of the rest nothing is known.</summary>
    internal static class EntityPlaces
    {
        public const int SIZE = 2204;

        public const int NUMBER = 0;
        public const int LIGHTING_NUMBER = 16;
        public const int LIGHTING_COLOR = 48;
        public const int ALPHA = 60;
        public const int DRIFT_ACROSS = 64;
        public const int DRIFT_DOWN = 68;
        public const int SOUND = 72;
        public const int LOOK_BITS = 104;
        public const int SCALE = 112;
        public const int PLACE = 124;
        public const int ANGLES = 136;
        public const int OFFSET = 160;
        public const int ADDS = 186;
        public const int SEEN_BITS = 192;
        public const int FLAGS = 200;
        public const int STATE_BITS = 208;
        public const int STOPS = 272;

        /// <summary>The sequence that it plays by itself.</summary>
        public const int OWN_LETTER = 436;
        public const int OWN_NUMBER = 437;

        /// <summary>The corner that a train has left for last, and one that it has not touched yet.</summary>
        public const int LEFT_FOR = 1644;
        public const int NOT_TOUCHED = 1680;

        /// <summary>Not 0 for the one whom the player leads.</summary>
        public const int LEADS = 1708;

        public const int WAIT = 1760;
        public const int NEXT = 1772;
        public const int LOWEST = 1776;
        public const int HIGHEST = 1788;
        public const int VELOCITY = 1860;
        public const int TURNING = 1872;
        public const int AWAY_ANGLES = 1932;
        public const int STAGE = 1988;
        public const int STEP = 2004;

        /// <summary>What it was asked to play: whether there is anything, and what and how.</summary>
        public const int IS_ASKED = 2124;
        public const int ASKED_NUMBER = 2125;
        public const int ASKED_LETTER = 2126;
        public const int ASKED_BITS = 2128;
        public const int ASKED_FRAME = 2130;

        /// <summary>The size of each field with a word.</summary>
        public const int WORD_SIZE = 80;

        /// <summary>
        /// The field for the word <see cref="WordKeys.TARGET"/>, which for some has that of
        /// <see cref="WordKeys.COMMAND"/>. For a train it names the corner after the one that it has left for.
        /// </summary>
        public const int TARGET = 998;

        public const int NAME = 1078;
        public const int MODEL = 1318;
        public const int CLASS = 1398;

        /// <summary>The fields that are laid over the words of a thing, but for the target.</summary>
        public static readonly IReadOnlyList<(int At, string Key)> WORDS = new[]
        {
            (276, "sequence"),
            (356, "wsequence"),
            (438, "touchconsole"),
            (678, "map"),
            (758, "message"),
            (838, "killtarget"),
            (918, "battlegroupname"),
            (NAME, WordKeys.NAME),
            (1158, "pathtarget"),
            (1238, "pathanim"),
            (1478, "team"),
        };
    }
}
