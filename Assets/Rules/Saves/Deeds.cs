namespace Overdue.Saves
{
    /// <summary>
    /// The numbers by which a save says what an entity does by itself next, what when it is used, and what at the end
    /// of its way. An older save has others for some of them.
    /// </summary>
    internal sealed class Deeds
    {
        // On the way of a door, a button, a lift and a train.
        public const int GOES_ON = 30;
        public const int LIFT_GOES_ON = 29;
        public const int DOOR_TURNS_ON = 3;
        public const int DOOR_TURNS_LAST = 2;

        // To set out for home.
        public const int DOOR_RETURNS = 16;
        public const int BUTTON_RETURNS = 7;
        public const int LIFT_RETURNS = 41;

        // At the end of the way.
        public const int DOOR_IS_AWAY = 15;
        public const int DOOR_IS_HOME = 14;
        public const int BUTTON_IS_AWAY = 6;
        public const int BUTTON_IS_HOME = 5;
        public const int LIFT_IS_AWAY = 44;
        public const int LIFT_IS_HOME = 43;
        public const int TRAIN_IS_THERE = 58;

        public const int TRAIN_LEAVES = 59;

        /// <summary>A zone with a line for the console can go off again.</summary>
        public const int LINE_IS_READY = 67;

        /// <param name="isOlder">Whether the save is of the older kind.</param>
        public Deeds(bool isOlder)
        {
            None = isOlder ? -1 : 0;
            ZoneIsReady = isOlder ? 61 : 34;
            SoundIsHeard = isOlder ? 13 : 53;
            GoesOff = isOlder ? 16 : 35;
        }

        /// <summary>It does nothing, or cannot be used.</summary>
        public int None { get; }

        /// <summary>A zone can go off again.</summary>
        public int ZoneIsReady { get; }

        /// <summary>A sound that has pauses is heard once more.</summary>
        public int SoundIsHeard { get; }

        /// <summary>For a zone that is used: it goes off.</summary>
        public int GoesOff { get; }
    }
}
