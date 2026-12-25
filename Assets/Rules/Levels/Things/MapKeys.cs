namespace Overdue.Levels
{
    /// <summary>The keys under which maps write about their things, as far as this part reads them.</summary>
    internal static class MapKeys
    {
        public const string CLASS = "classname";

        /// <summary>By this name others find the thing.</summary>
        public const string NAME = "targetname";

        /// <summary>The name of the thing that this one goes to.</summary>
        public const string TARGET = "target";

        public const string CONDITION = "spawncondition";

        /// <summary>A number whose bits say yes or no, and what to depends on the class.</summary>
        public const string FLAGS = "spawnflags";

        /// <summary>The entry of the dialogs that belongs to it.</summary>
        public const string SEQUENCE = "sequence";

        /// <summary>A model by its file; or a body of the map, as "*3".</summary>
        public const string MODEL = "model";

        public const string PLACE = "origin";

        /// <summary>Pitch, yaw and roll.</summary>
        public const string ANGLES = "angles";

        /// <summary>Only the yaw; for a body the direction in which it goes.</summary>
        public const string YAW = "angle";

        public const string LOWEST = "mins";

        public const string HIGHEST = "maxs";

        public const string SCALE = "scale";

        public const string SCALES_WHOLE = "newscaling";

        public const string OFFSET = "offset";

        public const string IS_SEEN_THROUGH = "alphaflags";

        public const string ALPHA = "alpha";

        public const string DRIFT_X = "scrollx";

        public const string DRIFT_Y = "scrolly";

        /// <summary>How much of a door stays where it was when it is open.</summary>
        public const string LIP = "lip";

        /// <summary>How many degrees a door turns.</summary>
        public const string TURN = "distance";

        /// <summary>How far a lift goes.</summary>
        public const string HEIGHT = "height";

        /// <summary>The number of the lamp that a light belongs to.</summary>
        public const string LAMP = "style";

        /// <summary>A sound, or several with ; between them.</summary>
        public const string SOUND = "noise";

        /// <summary>The pause before a sound comes again.</summary>
        public const string PAUSE = "wait";

        /// <summary>For sparks that are not there until somebody shows them.</summary>
        public const string SPARKS_ARE_OFF = "particle_disable";
    }
}
