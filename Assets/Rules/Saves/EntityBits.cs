namespace Overdue.Saves
{
    /// <summary>
    /// The bits in the block of an entity, by the <see cref="EntityPlaces"/> at which they stand, and the number that
    /// stands there for no entity. Those that a map writes are <see cref="FlagBits"/>.
    /// </summary>
    internal static class EntityBits
    {
        /// <summary>In <see cref="EntityPlaces.SOUND"/>.</summary>
        public const int IS_HEARD = 0x4000;

        // In LOOK_BITS. The last three are for what is made of a message.
        public const int HAS_LAMP = 0x800;
        public const int IS_PUT_AWAY = 0x2000;
        public const int SCALES_WHOLE = 0x4000000;
        public const int IS_FOG = 0x1000000;
        public const int IS_PARTICLES = 0x10000000;
        public const int IS_SPEW = 0x20000000;

        // In SEEN_BITS.
        public const int IS_NOT_SEEN = 0x1;
        public const int IS_SOMEBODY = 0x4;

        // In STATE_BITS. One that can be emptied has one of the first two.
        public const int IS_EMPTY = 0x20000;
        public const int IS_FULL = 0x4000;
        public const int CAN_BE_TAKEN = 0x2000;
        public const int IS_MEMBER = 0x10000;
        public const int CAN_FLY = 0x1;

        /// <summary>For the leader: the player does not move him, as while he talks. Others can have it too.</summary>
        public const int IS_HELD = 0x8000;

        /// <summary>
        /// Goes from somebody with <see cref="IS_HELD"/> when he gets the lead. Nobody knows what it says.
        /// </summary>
        public const int IS_KEPT_BACK = 0x80000;

        /// <summary>
        /// For a member who has joined, or was made to come along as a map was entered. The first program writes such
        /// a one only while he leads, and makes him anew from the party when it reads a save. A new block never has
        /// it: one who is made as a save is read has none either, and is written. Nor has one who has left the party.
        /// </summary>
        public const int HAS_JOINED = 0x100000;

        public const int IS_NOT_FIRST_OF_TEAM = 0x400;

        // In KIND_BITS. The first one goes with every kind but the nests.
        public const int HAS_KIND = unchecked((int)0x80000000);
        public const int IS_FLYER = 0x20000000;
        public const int HAS_SHADOW = 0x20;
        public const int IS_BUTTON = 0x400;
        public const int IS_SPRITE = 0x4002000;

        // Also in KIND_BITS: two that a wheel has by its flags. Nobody knows what they say.
        public const int FIRST_OF_WHEEL = 0x1000;
        public const int SECOND_OF_WHEEL = 0x2000;

        /// <summary>
        /// Also in KIND_BITS: somebody who walks stands on something, or is in something that he does not get out of.
        /// </summary>
        public const int IS_ON_GROUND = 0x40000000;

        // In IS_ASKED. The second one changes each time that something else is asked for.
        public const int HAS_ANY = 0x1;
        public const int TURNS_OVER = 0x2;

        // In ASKED_BITS. The second one goes with all.
        public const int LOOPS = 0x1;
        public const int IS_ASKED_FOR = 0x4;
        public const int HOLDS = 0x80;
        public const int IS_FRAME = 0x100;
        public const int IS_FRAME_OF_MODEL = 0x200;

        /// <summary>What a save has where the number of an entity could stand and there is none.</summary>
        public const int NOBODY = 16777215;
    }
}
