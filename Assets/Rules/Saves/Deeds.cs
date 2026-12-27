namespace Overdue.Saves
{
    /// <summary>
    /// The numbers by which a save says what an entity does by itself next, what at the end of its way, and what when
    /// it is used, when it is touched, and when something is in its way. An older save has others for some of them.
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

        // For what was harvested and rests. An older save has neither.
        public const int NEST_WAKES_UP = 78;
        public const int FLOWER_WAKES_UP = 80;

        // When it is used.
        public const int DOOR_IS_USED = 17;
        public const int BUTTON_IS_USED = 8;
        public const int LIFT_IS_USED = 45;
        public const int TRAIN_IS_USED = 61;
        public const int WHEEL_IS_USED = 50;
        public const int WALL_IS_USED = 74;
        public const int PARTICLES_ARE_USED = 37;
        public const int SPEW_IS_USED = 51;
        public const int PASSAGE_IS_USED = 4;
        public const int ZONE_IS_SWITCHED_ON = 69;
        public const int RELAY_IS_USED = 72;
        public const int SPEAKER_IS_USED = 54;
        public const int LAMP_IS_USED = 24;

        // When somebody touches it.
        public const int DOOR_IS_TOUCHED = 18;
        public const int BUTTON_IS_TOUCHED = 9;
        public const int LIFT_ZONE_IS_TOUCHED = 39;
        public const int ZONE_IS_TOUCHED = 36;
        public const int LINE_IS_TOUCHED = 65;
        public const int EXIT_IS_TOUCHED = 70;
        public const int PUSH_IS_TOUCHED = 71;

        // When something is in its way.
        public const int DOOR_IS_STOPPED = 12;
        public const int LIFT_IS_STOPPED = 40;
        public const int TRAIN_IS_STOPPED = 57;
        public const int WHEEL_IS_STOPPED = 49;

        // What comes next for one that has done nothing yet: a door, one that looks for the body it goes along with,
        // and one that looks for its train.
        public const int DOOR_BEGINS = 33;
        public const int COMPANION_BEGINS = 47;
        public const int CALL_BUTTON_BEGINS = 21;

        /// <param name="isOlder">Whether the save is of the older kind.</param>
        public Deeds(bool isOlder)
        {
            None = isOlder ? -1 : 0;
            ZoneIsReady = isOlder ? 61 : 34;
            SoundIsHeard = isOlder ? 13 : 53;
            GoesOff = isOlder ? 16 : 35;
            FlyerGoesOn = isOlder ? 54 : 23;
            WalkerIsTouched = isOlder ? 67 : 76;
            CornerIsTouched = isOlder ? 27 : 38;
            UseComes = isOlder ? 64 : 11;
        }

        /// <summary>It does nothing, or cannot be used.</summary>
        public int None { get; }

        /// <summary>A zone can go off again.</summary>
        public int ZoneIsReady { get; }

        /// <summary>A sound that has pauses is heard once more.</summary>
        public int SoundIsHeard { get; }

        /// <summary>For a zone that is used: it goes off.</summary>
        public int GoesOff { get; }

        /// <summary>What a flyer does next.</summary>
        public int FlyerGoesOn { get; }

        /// <summary>For somebody with a target who is touched.</summary>
        public int WalkerIsTouched { get; }

        /// <summary>For the corner of a path that is touched.</summary>
        public int CornerIsTouched { get; }

        /// <summary>A use that has waited comes.</summary>
        public int UseComes { get; }
    }
}
