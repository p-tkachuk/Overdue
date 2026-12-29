using System.Collections.Generic;

namespace Overdue.Saves
{
    /// <summary>
    /// Where the block of an entity has what is written when it is new and never again, beside the
    /// <see cref="EntityPlaces"/>. Of some nobody knows what they say, only what has to stand there.
    /// </summary>
    internal static class NewPlaces
    {
        /// <summary>For somebody: how fast he goes and runs in his size.</summary>
        public const int WALK_SPEED = 40;
        public const int RUN_SPEED = 44;

        /// <summary>For fog and sparks: two numbers out of the message, and between them a 1.</summary>
        public const int SPARKS_NUMBER = 20;
        public const int HAS_MESSAGE = 24;
        public const int SPARKS_BITS = 32;

        /// <summary>The message once more for these, in a field of its own size.</summary>
        public const int MESSAGE_AGAIN = 2136;
        public const int MESSAGE_SIZE = 65;

        public const int KIND_BITS = 100;

        /// <summary>Two numbers that the world and the first one of the party have, and nobody else.</summary>
        public const int GROUND_BITS = 184;
        public const int SECOND_GROUND_BITS = 228;

        /// <summary>What stops it, and how it moves, see <see cref="SavedMoves"/>.</summary>
        public const int STOPPED_BY = 196;
        public const int MOVES = 204;

        public const int HARM = 252;

        /// <summary>The number of the sound of a speaker.</summary>
        public const int SPEAKER_SOUND = 256;

        public const int IS_IN_USE = 264;

        /// <summary>Twelve entities by their numbers, one behind the other.</summary>
        public const int OTHERS = 1640;
        public const int COUNT_OF_OTHERS = 12;

        // Of those: what somebody stands on.
        public const int STANDS_ON = 1652;

        // Also of those: the lift of a zone and the zone of a lift, and in a team of doors the one behind and the first.
        public const int LIFT_OR_ZONE = 1660;
        public const int NEXT_OF_TEAM = 1664;
        public const int FIRST_OF_TEAM = 1668;

        /// <summary>Always the same number.</summary>
        public const int MARK = 1688;

        public const int DEED_WHEN_STOPPED = 1692;
        public const int DEED_WHEN_TOUCHED = 1700;

        /// <summary>The yaw of somebody.</summary>
        public const int YAW = 1720;

        /// <summary>
        /// Behind <see cref="EntityPlaces.OWN_SPEED"/>: how fast it gets up to that, and how fast it comes to rest.
        /// </summary>
        public const int SECOND_SPEED = 1728;
        public const int THIRD_SPEED = 1732;

        /// <summary>
        /// The ends of a way as they stand at <see cref="EntityPlaces.FIRST_END"/> and
        /// <see cref="EntityPlaces.SECOND_END"/>, or for a door that turns the angles there.
        /// </summary>
        public const int DRAWN_FIRST_END = 1836;
        public const int DRAWN_SECOND_END = 1848;

        /// <summary>The three sounds of a word, from the first on, and for a door those of another word.</summary>
        public const int SOUNDS = 1944;
        public const int OTHER_SOUNDS = 1956;

        /// <summary>Before <see cref="EntityPlaces.SPEED"/>.</summary>
        public const int SPEED_BEFORE = 1968;

        /// <summary>How long the way of a door is.</summary>
        public const int LENGTH_OF_WAY = 1980;

        /// <summary>The same as at <see cref="EntityPlaces.WAIT"/>, for what goes to and fro.</summary>
        public const int WAIT_AWAY = EntityPlaces.WAIT_AT_CORNER;

        /// <summary>A field beside the <see cref="EntityPlaces.WORDS"/>, which no reader looks at.</summary>
        public static readonly (int At, string Key) SURROUNDINGS = (1558, "envmap");

        /// <summary>The whole numbers that are words, each with a second word if it has one.</summary>
        public static readonly IReadOnlyList<(int At, string Key, string Other)> WHOLE_WORDS = new[]
        {
            (EntityPlaces.FLAGS, WordKeys.FLAGS, null),
            (212, WordKeys.STYLE, null),
            (216, WordKeys.SOUNDS_OF_WAY, null),
            (220, "count", "gridsize"),
            (HARM, WordKeys.HARM, "lowest"),
            (260, WordKeys.PARTICLE_BITS, null),
            (268, "particle_disable", null),
        };

        /// <summary>The same for the numbers that need not be whole.</summary>
        public static readonly IReadOnlyList<(int At, string Key, string Other)> NUMBER_WORDS = new[]
        {
            (EntityPlaces.OWN_SPEED, WordKeys.SPEED, null),
            (SECOND_SPEED, WordKeys.GETS_FASTER_BY, null),
            (THIRD_SPEED, WordKeys.SLOWS_BY, null),
            (EntityPlaces.LOUDNESS, "volume", null),
            (EntityPlaces.GETS_LOST, "attenuation", null),
            (EntityPlaces.WAIT, WordKeys.WAIT, null),
            (1764, "delay", null),
            (1768, "random", "norandom"),
        };
    }
}
