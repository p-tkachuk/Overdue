namespace Overdue.Saves
{
    /// <summary>
    /// The bits in the block of an entity, by the <see cref="EntityPlaces"/> at which they stand, and the number that
    /// stands there for no entity.
    /// </summary>
    internal static class EntityBits
    {
        /// <summary>In <see cref="EntityPlaces.SOUND"/>.</summary>
        public const int IS_HEARD = 0x4000;

        // In LOOK_BITS.
        public const int HAS_LAMP = 0x800;
        public const int IS_PUT_AWAY = 0x2000;
        public const int SCALES_WHOLE = 0x4000000;

        /// <summary>In <see cref="EntityPlaces.SEEN_BITS"/>.</summary>
        public const int IS_NOT_SEEN = 0x1;

        // In STATE_BITS. One that can be emptied has one of the two.
        public const int IS_EMPTY = 0x20000;
        public const int IS_FULL = 0x4000;

        // In FLAGS, where each class has its own: a lamp that is out, a speaker that is heard all the time and is on,
        // or is off, a train that was set going. A wall with one of the last two can still be used when it has gone.
        public const int LAMP_IS_OUT = 0x1;
        public const int SPEAKER_IS_ON = 0x1;
        public const int SPEAKER_IS_OFF = 0x2;
        public const int IS_SET_GOING = 0x1;
        public const int CAN_COME_BACK = 0x2 | 0x4;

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
