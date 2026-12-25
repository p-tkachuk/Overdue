using System;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>The classes that are something of their own here, in small letters.</summary>
    internal static class Classes
    {
        public const string DOOR = "func_door";
        public const string TURNING_DOOR = "func_door_rotating";
        public const string BUTTON = "func_button";
        public const string LIFT = "func_plat";
        public const string WHEEL = "func_rotating";
        public const string TRAIN = "func_train";
        public const string WALL = "func_wall";
        public const string PASSAGE = "func_areaportal";
        public const string CORNER = "path_corner";
        public const string ZONE = "trigger_multiple";
        public const string ZONE_FOR_ONCE = "trigger_once";
        public const string ZONE_WITH_LINE = "trigger_console";
        public const string ZONE_THAT_PUSHES = "trigger_push";
        public const string EXIT = "trigger_changelevel";
        public const string RELAY = "trigger_relay";
        public const string CALL_BUTTON = "trigger_elevator";
        public const string COMPANION = "func_ridebox";
        public const string FOG = "func_fog";
        public const string PARTICLES = "func_particle";
        public const string SPEW = "spew";
        public const string LAMP = "light";
        public const string SPEAKER = "target_speaker";
        public const string LIFT_ZONE = "lift_zone";
        public const string WAITING_USE = "waiting_use";

        // What a save calls the last two. It is read in any case.
        private const string SAVED_LIFT_ZONE = "noclass";
        private const string SAVED_WAITING_USE = "DelayedUse";

        /// <summary>The class of an entity in small letters; empty for one without.</summary>
        public static string Of(Entity entity) => entity.Words.Find(WordKeys.CLASS).ToLowerInvariant();

        public static bool Is(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        /// <summary>What the program calls a class of a save.</summary>
        public static string NameHere(string saved) =>
            Is(saved, SAVED_LIFT_ZONE) ? LIFT_ZONE : Is(saved, SAVED_WAITING_USE) ? WAITING_USE : saved;

        /// <summary>What a save calls a class of the program.</summary>
        public static string NameInSave(string here) =>
            Is(here, LIFT_ZONE) ? SAVED_LIFT_ZONE : Is(here, WAITING_USE) ? SAVED_WAITING_USE : here;
    }
}
