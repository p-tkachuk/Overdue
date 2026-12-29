namespace Overdue.Saves
{
    /// <summary>The keys of the words that something here goes by.</summary>
    internal static class WordKeys
    {
        public const string CLASS = "classname";
        public const string MODEL = "model";
        public const string NAME = "targetname";
        public const string PLACE = "origin";
        public const string TARGET = "target";

        /// <summary>A line for the console. In a save it stands where a target does.</summary>
        public const string COMMAND = "command";

        public const string WAIT = "wait";
        public const string SOUND = "noise";

        /// <summary>The number of a lamp, or of a passage.</summary>
        public const string STYLE = "style";

        public const string COLOR = "rgb";

        /// <summary>The yaw alone, or for what goes or pushes its direction, see <see cref="Heading"/>.</summary>
        public const string ANGLE = "angle";

        public const string ANGLES = "angles";

        /// <summary>What a class can be told, a bit for each, see <see cref="FlagBits"/>.</summary>
        public const string FLAGS = "spawnflags";

        public const string MESSAGE = "message";
        public const string TEAM = "team";
        public const string SPEED = "speed";

        /// <summary>How fast a body gets up to its speed, and how fast it comes to rest.</summary>
        public const string GETS_FASTER_BY = "accel";
        public const string SLOWS_BY = "decel";

        /// <summary>A door or a train with a 1 here makes no sound on its way.</summary>
        public const string SOUNDS_OF_WAY = "sounds";
        public const int NO_SOUNDS_OF_WAY = 1;

        /// <summary>How much a body hurts whom it runs into.</summary>
        public const string HARM = "dmg";

        /// <summary>By how much a door stops short, how far one turns, and how far a lift goes down.</summary>
        public const string LIP = "lip";
        public const string DISTANCE = "distance";
        public const string HEIGHT = "height";

        /// <summary>The sounds that a door makes at the other end of its way.</summary>
        public const string OTHER_SOUND = "noise2";

        /// <summary>From where on a sound gets lost, how far it is heard, and whether height does not count.</summary>
        public const string LEAST = "min";
        public const string MOST = "max";
        public const string IS_FLAT = "force_2d";

        public const string PARTICLE_BITS = "particleflags";
        public const string LIGHTING = "lighting";

        /// <summary>The three numbers of <see cref="COLOR"/> in words of their own.</summary>
        public const string RED = "r";
        public const string GREEN = "g";
        public const string BLUE = "b";

        /// <summary>Of the world: its sky, how fast that turns, and about what.</summary>
        public const string SKY = "sky";
        public const string SKY_SPEED = "skyrotate";
        public const string SKY_AXIS = "skyaxis";

        public const string SCALES_WHOLE = "newscaling";
        public const string SCALE = "scale";
        public const string OFFSET = "offset";
    }
}
