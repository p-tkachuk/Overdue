using System;
using System.Collections.Generic;

namespace Overdue.Levels
{
    /// <summary>
    /// The classes of things in maps that the game's table does not have. Their names are asked for and compared in
    /// small letters.
    /// </summary>
    internal static class MapClasses
    {
        public const string DOOR = "func_door";
        public const string TURNING_DOOR = "func_door_rotating";
        public const string LIFT = "func_plat";
        public const string TRAIN = "func_train";
        public const string WALL = "func_wall";
        public const string UNSEEN_BODY = "func_ridebox";
        public const string FOG = "func_fog";
        public const string PARTICLES = "func_particle";
        public const string ZONE = "trigger_multiple";

        /// <summary>A place on the way of a train or of somebody who walks.</summary>
        public const string CORNER = "path_corner";

        public const string GRID = "path_grid_center";
        public const string SPARKS = "spew";
        public const string SPEAKER = "target_speaker";
        public const string LIGHT = "light";

        /// <summary>Where the leader of the party can come in.</summary>
        public const string LEADER_START = "info_player_start";

        /// <summary>Where the others of the party can.</summary>
        public const string PARTY_START = "info_party_start";

        /// <summary>The zone of a lift. No map writes this one: the name is our own.</summary>
        public const string LIFT_ZONE = "lift_zone";

        private const string ZONES = "trigger_";

        /// <summary>The class that somebody's or something's words give it; null for none.</summary>
        public static string NameOf(IReadOnlyDictionary<string, string> words) =>
            words.Read(MapKeys.CLASS)?.ToLowerInvariant();

        /// <summary>
        /// Whether a level has use for a thing that is not in the table. Most lights were only of use when the map was
        /// made; one with a name can be switched.
        /// </summary>
        /// <param name="name">Its class.</param>
        public static bool AreOfUse(string name, IReadOnlyDictionary<string, string> words) =>
            name == LIGHT ? words.Has(MapKeys.NAME) : IsKnown(name);

        public static bool IsDoor(string name) => name == DOOR || name == TURNING_DOOR;

        /// <summary>Whether who is in it touches it, if it has a body.</summary>
        public static bool IsZone(string name) => name.StartsWith(ZONES, StringComparison.Ordinal);

        public static bool IsStart(string name) => name == LEADER_START || name == PARTY_START;

        /// <summary>The words of the zone that belongs to a lift.</summary>
        public static IReadOnlyDictionary<string, string> WordsOfLiftZone() =>
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [MapKeys.CLASS] = LIFT_ZONE };

        private static bool IsKnown(string name) => name is DOOR or TURNING_DOOR or LIFT or TRAIN or WALL or UNSEEN_BODY
            or FOG or PARTICLES or ZONE or CORNER or GRID or SPARKS or SPEAKER or LEADER_START or PARTY_START
            or "func_areaportal" or "func_button" or "func_rotating" or "trigger_changelevel" or "trigger_console"
            or "trigger_elevator" or "trigger_once" or "trigger_push" or "trigger_relay" or "viewthing";
    }
}
