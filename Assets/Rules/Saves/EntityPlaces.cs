using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>Where the block of an entity has what, behind its head. Of the rest nothing is known.</summary>
    internal static class EntityPlaces
    {
        public const int SIZE = 2204;

        public const int NUMBER = 0;
        public const int LIGHTING_NUMBER = 16;

        /// <summary>For the world: the color of its lamp.</summary>
        public const int LIGHTING_COLOR = 48;

        public const int ALPHA = 60;
        public const int DRIFT_ACROSS = 64;
        public const int DRIFT_DOWN = 68;

        /// <summary>
        /// Its lasting sound, see <see cref="SoundNumber"/>, and how that gets lost when it does so fast.
        /// </summary>
        public const int SOUND = 72;
        public const int SOUND_LOST = 76;

        /// <summary>The same two for the sound that a door and its like make on their way.</summary>
        public const int WAY_SOUND = 80;
        public const int WAY_SOUND_LOST = 84;

        public const int LOOK_BITS = 104;
        public const int SCALE = 112;
        public const int PLACE = 124;

        /// <summary>For the world: those of the direction to its lamp.</summary>
        public const int ANGLES = 136;

        /// <summary>The place once more, and for some a third time.</summary>
        public const int PLACE_AGAIN = 148;
        public const int THIRD_PLACE = 172;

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

        /// <summary>Who has set off a zone that has a line for the console, while it rests.</summary>
        public const int SET_OFF_BY = 1648;

        /// <summary>What it does by itself next, and what when it is used, see <see cref="Deeds"/>.</summary>
        public const int NEXT_DEED = 1696;
        public const int DEED_WHEN_USED = 1704;

        /// <summary>1 for the one whom the player leads, and 0 for all others.</summary>
        public const int LEADS = 1708;

        /// <summary>
        /// How fast it goes or turns in a second by its word, or by its class without one. For somebody: how far he
        /// goes in a tick.
        /// </summary>
        public const int OWN_SPEED = 1724;

        public const int LOUDNESS = 1740;
        public const int GETS_LOST = 1744;
        public const int WAIT = 1760;
        public const int NEXT = 1772;
        public const int LOWEST = 1776;
        public const int HIGHEST = 1788;

        /// <summary>The corners of the box in the map that it takes, all 0 for one that takes none.</summary>
        public const int SPACE_LOWEST = 1800;
        public const int SPACE_HIGHEST = 1812;

        public const int BOX_SIZE = 1824;
        public const int VELOCITY = 1860;
        public const int TURNING = 1872;

        /// <summary>
        /// The direction in which a door goes, or a zone pushes, with a length of 1. For what turns: about which axis.
        /// </summary>
        public const int HEADING = 1884;

        /// <summary>The two ends of the way of a door and its like. A lift is away at the first.</summary>
        public const int FIRST_END = 1896;
        public const int SECOND_END = 1920;

        /// <summary>The same for the angles of a door that turns.</summary>
        public const int HOME_ANGLES = 1908;
        public const int AWAY_ANGLES = 1932;

        /// <summary>The number of the sound that it makes on its way, the second one of its word.</summary>
        public const int SOUND_OF_WAY = 1948;

        /// <summary>How fast it goes or turns in a second, and by how much a lift gets slower.</summary>
        public const int SPEED = 1972;
        public const int SLOWS_BY = 1976;

        /// <summary>How long a train will wait at the corner that it goes to.</summary>
        public const int WAIT_AT_CORNER = 1984;

        public const int STAGE = 1988;

        /// <summary>The direction to the end of its way, how far that is, and what it does there.</summary>
        public const int DIRECTION = 1992;
        public const int DISTANCE = 2016;
        public const int DEED_AT_END = 2024;

        /// <summary>For a lift: its last step, its speed once more, a 0, and the way that it needs to halt.</summary>
        public const int STEP = 2004;
        public const int SPEED_AGAIN = 2008;
        public const int NOTHING_ON_WAY = 2012;
        public const int HALTS_WITHIN = 2020;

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
