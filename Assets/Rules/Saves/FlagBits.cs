namespace Overdue.Saves
{
    /// <summary>
    /// The bits at <see cref="EntityPlaces.FLAGS"/>, which begin as a map writes them. Each class has its own.
    /// </summary>
    internal static class FlagBits
    {
        /// <summary>A door is drawn where it comes to, and at home at the other end of its way.</summary>
        public const int DOOR_BEGINS_AWAY = 0x1;

        /// <summary>For both a door that turns and a wheel. Without a bit for its axis it turns by the yaw.</summary>
        public const int TURNS_BACK = 0x2;
        public const int DOOR_TURNS_BY_ROLL = 0x40;
        public const int DOOR_TURNS_BY_PITCH = 0x80;
        public const int WHEEL_TURNS_BY_ROLL = 0x4;
        public const int WHEEL_TURNS_BY_PITCH = 0x8;

        /// <summary>A wheel with this one is touched while it turns.</summary>
        public const int WHEEL_IS_TOUCHED = 0x10;

        /// <summary>What is in its way stops a wheel with this one, as it stops a button.</summary>
        public const int WHEEL_IS_HELD_UP = 0x20;

        /// <summary>For each of these two a wheel has a bit of its own, see <see cref="EntityBits"/>.</summary>
        public const int WHEEL_HAS_FIRST_BIT = 0x40;
        public const int WHEEL_HAS_SECOND_BIT = 0x80;

        public const int TRAIN_IS_SET_GOING = 0x1;
        public const int TRAIN_DOES_NO_HARM = 0x4;

        /// <summary>A wall with one of the first two can still be used when it has gone.</summary>
        public const int WALL_CAN_COME_BACK = WALL_IS_SWITCHED | WALL_IS_SWITCHED_OFTEN;
        public const int WALL_IS_SWITCHED = 0x2;
        public const int WALL_IS_SWITCHED_OFTEN = 0x4;
        public const int WALL_STAYS_USED = 0x8;

        public const int LAMP_IS_OUT = 0x1;

        /// <summary>A speaker that is heard all the time has one of the two.</summary>
        public const int SPEAKER_IS_ON = 0x1;
        public const int SPEAKER_IS_OFF = 0x2;
    }
}
